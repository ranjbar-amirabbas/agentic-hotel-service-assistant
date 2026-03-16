using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.KnowledgeService;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using HotelGuestAgenticSupportPlatform.ServiceCatalogService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HotelGuestAgenticSupportPlatform.AgentCore;

public sealed class AgentWorkflowOrchestrator(
    IWorkflowStateService workflowStateService,
    IKnowledgeService knowledgeService,
    IServiceCatalogQueries serviceCatalogQueries,
    ILlmClient llmClient,
    IEventBus eventBus,
    ILogger<AgentWorkflowOrchestrator> logger) : IAgentWorkflowOrchestrator
{
    public async Task<AgentExecutionResult> ProcessGuestMessageAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        var messagePayload = integrationEvent.DeserializePayload<GuestMessageReceivedPayload>();
        var workflow = await workflowStateService.CreateWorkflowAsync(
            integrationEvent.ChatSessionId,
            messagePayload.ChatMessageId,
            integrationEvent.CorrelationId,
            cancellationToken);

        await workflowStateService.LogStepAsync(
            workflow.Id,
            "guest-message",
            "input",
            messagePayload,
            cancellationToken);

        var interpretation = await InterpretAsync(
            messagePayload.Message,
            messagePayload.RoomNumber ?? integrationEvent.RoomNumber,
            cancellationToken);

        await workflowStateService.LogStepAsync(
            workflow.Id,
            "intent-classification",
            "classification",
            interpretation,
            cancellationToken);

        var classificationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestIntentClassified,
            integrationEvent.CorrelationId,
            integrationEvent.ChatSessionId,
            integrationEvent.GuestId,
            interpretation.RoomNumber,
            new GuestIntentClassifiedPayload(
                interpretation.Intent,
                interpretation.Urgency,
                interpretation.SuggestedAction,
                interpretation.RoomNumber,
                interpretation.RequestedItem,
                interpretation.Quantity,
                interpretation.NeedsClarification,
                interpretation.ClarificationQuestion,
                interpretation.Summary,
                interpretation.Entities));

        await PublishWorkflowEventAsync(
            KafkaTopics.AgentWorkflowEvents,
            classificationEvent,
            "Intent classified",
            $"{interpretation.Intent} / {interpretation.SuggestedAction}",
            workflow.Id,
            new
            {
                interpretation.Intent,
                interpretation.Urgency,
                interpretation.RoomNumber,
                interpretation.RequestedItem,
                interpretation.Quantity
            },
            cancellationToken);

        IReadOnlyList<KnowledgeSnippet> knowledge;
        try
        {
            knowledge = await knowledgeService.SearchAsync(messagePayload.Message, 4, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Knowledge retrieval failed. Continuing without RAG context.");
            knowledge = [];
        }

        await workflowStateService.LogStepAsync(workflow.Id, "knowledge-retrieval", "knowledge", knowledge, cancellationToken);

        var knowledgeEvent = IntegrationEventFactory.Create(
            EventTypes.KnowledgeRetrieved,
            integrationEvent.CorrelationId,
            integrationEvent.ChatSessionId,
            integrationEvent.GuestId,
            interpretation.RoomNumber,
            new KnowledgeRetrievedPayload(messagePayload.Message, knowledge));

        await PublishWorkflowEventAsync(
            KafkaTopics.AgentWorkflowEvents,
            knowledgeEvent,
            "Knowledge retrieved",
            $"Retrieved {knowledge.Count} knowledge snippets.",
            workflow.Id,
            knowledge,
            cancellationToken);

        Guid? serviceRequestId = null;
        string response;

        if (interpretation.SuggestedAction == AgentActionType.CreateServiceRequest && !interpretation.NeedsClarification)
        {
            var requestKind = MapRequestKind(interpretation.Intent);
            var request = await workflowStateService.CreateServiceRequestAsync(
                integrationEvent.ChatSessionId,
                workflow.Id,
                integrationEvent.CorrelationId,
                requestKind,
                interpretation.Summary,
                messagePayload.Message,
                interpretation.RequestedItem,
                interpretation.Quantity,
                interpretation.RoomNumber,
                interpretation.Urgency,
                cancellationToken);

            serviceRequestId = request.Id;
            await workflowStateService.LogStepAsync(workflow.Id, "service-request", "action", request, cancellationToken);

            var requestEventType = requestKind switch
            {
                ServiceRequestKind.Maintenance => EventTypes.MaintenanceRequestCreated,
                ServiceRequestKind.Housekeeping => EventTypes.HousekeepingRequestCreated,
                _ => EventTypes.ServiceRequestCreated
            };

            var requestEvent = IntegrationEventFactory.Create(
                requestEventType,
                integrationEvent.CorrelationId,
                integrationEvent.ChatSessionId,
                integrationEvent.GuestId,
                interpretation.RoomNumber,
                new ServiceRequestCreatedPayload(
                    request.Id,
                    request.Kind,
                    request.Summary,
                    request.Details,
                    request.RoomNumber,
                    request.Urgency));

            await PublishWorkflowEventAsync(
                KafkaTopics.ServiceRequestEvents,
                requestEvent,
                "Service request created",
                request.Summary,
                workflow.Id,
                request,
                cancellationToken);
        }

        var wantsFoodOverview = WantsFoodOverview(messagePayload.Message, interpretation);
        var wantsServiceOverview = WantsServiceOverview(messagePayload.Message, interpretation);

        var menuItems = interpretation.Intent is IntentType.MenuQuestion or IntentType.FoodOrder
            ? wantsFoodOverview
                ? await serviceCatalogQueries.GetMenuAsync(cancellationToken)
                : await serviceCatalogQueries.SearchMenuAsync(GetMenuFilter(messagePayload.Message), cancellationToken)
            : [];

        var relevantServices = wantsServiceOverview
            ? await serviceCatalogQueries.GetServicesAsync(cancellationToken)
            : interpretation.Intent is IntentType.MenuQuestion or IntentType.FoodOrder
                ? (await serviceCatalogQueries.GetServicesAsync(cancellationToken))
                    .Where(service => service.Category.Contains("Food", StringComparison.OrdinalIgnoreCase))
                    .ToArray()
                : await serviceCatalogQueries.SearchServicesAsync(BuildServiceSearchQuery(messagePayload.Message, interpretation), cancellationToken);

        response = interpretation.NeedsClarification
            ? interpretation.ClarificationQuestion ?? "Could you share a few more details so I can help?"
            : await GenerateFinalResponseAsync(
                messagePayload.Message,
                interpretation,
                knowledge,
                menuItems,
                relevantServices,
                serviceRequestId,
                cancellationToken);

        var assistantMessage = await workflowStateService.AddAssistantMessageAsync(
            integrationEvent.ChatSessionId,
            response,
            integrationEvent.CorrelationId,
            cancellationToken);

        await workflowStateService.LogStepAsync(
            workflow.Id,
            "assistant-response",
            "response",
            new { response, assistantMessageId = assistantMessage.Id },
            cancellationToken);

        await workflowStateService.CompleteWorkflowAsync(
            workflow.Id,
            interpretation.NeedsClarification ? WorkflowStatus.WaitingForClarification : WorkflowStatus.Completed,
            interpretation.Intent,
            interpretation.SuggestedAction,
            interpretation.Urgency,
            interpretation.RoomNumber,
            interpretation.Summary,
            response,
            cancellationToken);

        var responseEvent = IntegrationEventFactory.Create(
            EventTypes.GuestResponseGenerated,
            integrationEvent.CorrelationId,
            integrationEvent.ChatSessionId,
            integrationEvent.GuestId,
            interpretation.RoomNumber,
            new GuestResponseGeneratedPayload(
                workflow.Id,
                response,
                interpretation.SuggestedAction,
                interpretation.Intent,
                interpretation.RoomNumber,
                serviceRequestId));

        await PublishWorkflowEventAsync(
            KafkaTopics.AgentWorkflowEvents,
            responseEvent,
            "Response ready",
            response,
            workflow.Id,
            new { response, assistantMessageId = assistantMessage.Id, serviceRequestId },
            cancellationToken);

        return new AgentExecutionResult(
            workflow.Id,
            integrationEvent.ChatSessionId,
            integrationEvent.CorrelationId,
            interpretation.Intent,
            interpretation.Urgency,
            interpretation.SuggestedAction,
            response,
            interpretation.RoomNumber,
            serviceRequestId,
            knowledge);
    }

    private async Task<AgentInterpretation> InterpretAsync(
        string guestMessage,
        string? existingRoomNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            var llmResult = await TryInterpretWithLlmAsync(guestMessage, existingRoomNumber, cancellationToken);
            if (llmResult is not null)
            {
                return llmResult;
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "LLM interpretation failed. Falling back to heuristics.");
        }

        return HeuristicInterpret(guestMessage, existingRoomNumber);
    }

    private async Task<AgentInterpretation?> TryInterpretWithLlmAsync(
        string guestMessage,
        string? existingRoomNumber,
        CancellationToken cancellationToken)
    {
        var systemPrompt = """
            You classify hotel guest support messages.
            Return strict JSON with these fields:
            intent, urgency, suggestedAction, roomNumber, requestedItem, quantity, needsClarification, clarificationQuestion, summary, entities.
            intent values: Unknown, HousekeepingRequest, MaintenanceIssue, MenuQuestion, FoodOrder, PolicyQuestion, AmenitiesQuestion, FrontDeskQuestion, HumanEscalation
            urgency values: Low, Medium, High, Critical
            suggestedAction values: Answer, AskClarification, CreateServiceRequest, EscalateToHuman
            entities must be an object of string keys to string values.
            Choose AskClarification when a room number is required but missing.
            """;

        var userPrompt = $"""
            Existing room number: {existingRoomNumber ?? "none"}
            Guest message: {guestMessage}
            """;

        var raw = await llmClient.CompleteAsync(systemPrompt, userPrompt, expectJson: true, cancellationToken);
        using var document = JsonDocument.Parse(raw);
        var root = document.RootElement;

        var intent = Enum.TryParse<IntentType>(root.GetProperty("intent").GetString(), true, out var parsedIntent)
            ? parsedIntent
            : IntentType.Unknown;

        var urgency = Enum.TryParse<UrgencyLevel>(root.GetProperty("urgency").GetString(), true, out var parsedUrgency)
            ? parsedUrgency
            : UrgencyLevel.Low;

        var action = Enum.TryParse<AgentActionType>(root.GetProperty("suggestedAction").GetString(), true, out var parsedAction)
            ? parsedAction
            : AgentActionType.Answer;

        var roomNumber = root.TryGetProperty("roomNumber", out var roomNode) && roomNode.ValueKind == JsonValueKind.String
            ? roomNode.GetString()
            : existingRoomNumber;

        var entities = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("entities", out var entitiesNode) && entitiesNode.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in entitiesNode.EnumerateObject())
            {
                entities[property.Name] = property.Value.ToString();
            }
        }

        return new AgentInterpretation(
            intent,
            urgency,
            action,
            roomNumber,
            root.TryGetProperty("requestedItem", out var requestedItemNode) ? requestedItemNode.GetString() : null,
            root.TryGetProperty("quantity", out var quantityNode) && quantityNode.TryGetInt32(out var quantity) ? quantity : null,
            root.TryGetProperty("needsClarification", out var clarificationNode) && clarificationNode.GetBoolean(),
            root.TryGetProperty("clarificationQuestion", out var questionNode) ? questionNode.GetString() : null,
            root.TryGetProperty("summary", out var summaryNode) ? summaryNode.GetString() ?? guestMessage : guestMessage,
            entities);
    }

    private static AgentInterpretation HeuristicInterpret(string guestMessage, string? existingRoomNumber)
    {
        var normalized = guestMessage.Trim().ToLowerInvariant();
        var extractedRoom = ExtractRoomNumber(normalized) ?? existingRoomNumber;
        var requestedItem = ExtractRequestedItem(normalized);
        var quantity = ExtractQuantity(normalized);

        var (intent, action) = normalized switch
        {
            var text when text.Contains("breakfast") && (text.Contains("time") || text.Contains("hour") || text.Contains("served"))
                => (IntentType.PolicyQuestion, AgentActionType.Answer),
            var text when IsFoodOrder(text)
                => (IntentType.FoodOrder, AgentActionType.CreateServiceRequest),
            var text when IsMenuBrowseQuestion(text)
                => (IntentType.MenuQuestion, AgentActionType.Answer),
            var text when text.Contains("towel") || text.Contains("sheet") || text.Contains("pillow") || text.Contains("blanket") || text.Contains("clean")
                => (IntentType.HousekeepingRequest, AgentActionType.CreateServiceRequest),
            var text when text.Contains("ac") || text.Contains("air conditioning") || text.Contains("tv") || text.Contains("hot water") || text.Contains("light") || text.Contains("not working")
                => (IntentType.MaintenanceIssue, AgentActionType.CreateServiceRequest),
            var text when text.Contains("breakfast") || text.Contains("checkout") || text.Contains("late checkout")
                => (IntentType.PolicyQuestion, normalized.Contains("late checkout") ? AgentActionType.CreateServiceRequest : AgentActionType.Answer),
            var text when IsServiceOverview(text)
                => (IntentType.FrontDeskQuestion, AgentActionType.Answer),
            var text when text.Contains("wifi") || text.Contains("parking") || text.Contains("gym") || text.Contains("pool") || text.Contains("amenities")
                => (IntentType.AmenitiesQuestion, AgentActionType.Answer),
            _ => (IntentType.FrontDeskQuestion, AgentActionType.Answer)
        };

        var urgency = normalized.Contains("smoke") || normalized.Contains("electrical") || normalized.Contains("leak")
            ? UrgencyLevel.Critical
            : normalized.Contains("urgent") || normalized.Contains("asap") || normalized.Contains("not working")
                ? UrgencyLevel.High
                : normalized.Contains("today") || normalized.Contains("please")
                    ? UrgencyLevel.Medium
                    : UrgencyLevel.Low;

        var needsClarification = action == AgentActionType.CreateServiceRequest && string.IsNullOrWhiteSpace(extractedRoom);
        var clarificationQuestion = needsClarification
            ? "I can help with that. What room number should I attach to the request?"
            : null;

        return new AgentInterpretation(
            intent,
            urgency,
            needsClarification ? AgentActionType.AskClarification : action,
            extractedRoom,
            requestedItem,
            quantity,
            needsClarification,
            clarificationQuestion,
            guestMessage,
            new Dictionary<string, string?>
            {
                ["roomNumber"] = extractedRoom,
                ["requestedItem"] = requestedItem,
                ["quantity"] = quantity?.ToString()
            });
    }

    private async Task<string> GenerateFinalResponseAsync(
        string guestMessage,
        AgentInterpretation interpretation,
        IReadOnlyList<KnowledgeSnippet> knowledge,
        IReadOnlyList<MenuItemView> menuItems,
        IReadOnlyList<CatalogServiceView> relevantServices,
        Guid? serviceRequestId,
        CancellationToken cancellationToken)
    {
        try
        {
            var prompt = BuildResponsePrompt(guestMessage, interpretation, knowledge, menuItems, relevantServices, serviceRequestId);
            var response = await llmClient.CompleteAsync(
                "You are a concise hotel guest support assistant. Be helpful, operationally clear, and do not invent policies.",
                prompt,
                expectJson: false,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(response))
            {
                return response.Trim();
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "LLM response generation failed. Falling back to deterministic response.");
        }

        return BuildFallbackResponse(guestMessage, interpretation, knowledge, menuItems, relevantServices, serviceRequestId);
    }

    private string BuildResponsePrompt(
        string guestMessage,
        AgentInterpretation interpretation,
        IReadOnlyList<KnowledgeSnippet> knowledge,
        IReadOnlyList<MenuItemView> menuItems,
        IReadOnlyList<CatalogServiceView> relevantServices,
        Guid? serviceRequestId)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Guest message: {guestMessage}");
        builder.AppendLine($"Detected intent: {interpretation.Intent}");
        builder.AppendLine($"Urgency: {interpretation.Urgency}");
        builder.AppendLine($"Action: {interpretation.SuggestedAction}");
        builder.AppendLine($"Room number: {interpretation.RoomNumber ?? "unknown"}");
        builder.AppendLine($"Requested item: {interpretation.RequestedItem ?? "none"}");
        builder.AppendLine($"Service request id: {serviceRequestId?.ToString() ?? "none"}");
        builder.AppendLine("Knowledge snippets:");

        foreach (var snippet in knowledge)
        {
            builder.AppendLine($"- {snippet.Title}: {snippet.Text}");
        }

        if (menuItems.Count > 0)
        {
            builder.AppendLine("Structured menu items:");
            foreach (var item in menuItems.Take(6))
            {
                builder.AppendLine($"- {item.Section}: {item.Name} (${item.Price}) - {item.Description}");
            }
        }

        if (relevantServices.Count > 0)
        {
            builder.AppendLine("Relevant services:");
            foreach (var service in relevantServices.Take(4))
            {
                builder.AppendLine($"- {service.Name} [{service.Category}] availability {service.Availability} - {service.Description}");
            }
        }

        builder.AppendLine("Write a guest-facing answer in 2-4 sentences.");
        return builder.ToString();
    }

    private static string BuildFallbackResponse(
        string guestMessage,
        AgentInterpretation interpretation,
        IReadOnlyList<KnowledgeSnippet> knowledge,
        IReadOnlyList<MenuItemView> menuItems,
        IReadOnlyList<CatalogServiceView> relevantServices,
        Guid? serviceRequestId)
    {
        if (menuItems.Count > 0)
        {
            if (WantsFoodOverview(guestMessage, interpretation))
            {
                var sectionSummary = menuItems
                    .GroupBy(item => item.Section)
                    .OrderBy(group => group.Key)
                    .Select(group => $"{group.Key}: {JoinAsSentence(group.Take(3).Select(item => $"{item.Name} (${item.Price:0.##})").ToArray())}")
                    .Take(3)
                    .ToArray();

                return $"We currently offer {string.Join("; ", sectionSummary)}. Breakfast service runs {relevantServices.FirstOrDefault(service => service.Name.Contains("Breakfast", StringComparison.OrdinalIgnoreCase))?.Availability ?? "06:30 - 10:30"}, and room service is available from 11:00 AM to 10:00 PM. If you'd like, tell me whether you want breakfast, dinner, or drinks and I’ll narrow it down.";
            }

            var sections = menuItems
                .Select(item => item.Section)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(section => section)
                .ToArray();
            var intro = sections.Length == 1
                ? $"{sections[0].ToLowerInvariant()} room service options"
                : "room service options";
            var items = JoinAsSentence(menuItems.Take(4).Select(x => $"{x.Name} (${x.Price:0.##})").ToArray());
            var featuredItem = menuItems.FirstOrDefault(x => x.IsAvailable);
            var detail = featuredItem is null
                ? "The kitchen team can confirm current availability"
                : $"{featuredItem.Name} includes {featuredItem.Description.Trim().TrimEnd('.').ToLowerInvariant()}";

            return $"Here are today's {intro}: {items}. {detail}. Room service is available daily from 11:00 AM to 10:00 PM, and I can help you place an order if you'd like.";
        }

        if (serviceRequestId.HasValue)
        {
            var service = SelectPrimaryService(relevantServices, interpretation);
            var itemLabel = BuildRequestedItemLabel(interpretation);
            return interpretation.Intent switch
            {
                IntentType.HousekeepingRequest => $"I've sent a housekeeping request for {itemLabel} to room {interpretation.RoomNumber}. Housekeeping is available {service?.Availability ?? "24/7"}, and the team should bring it up shortly. Reference: {serviceRequestId}.",
                IntentType.MaintenanceIssue => $"I've logged a maintenance request for {itemLabel} in room {interpretation.RoomNumber}. Maintenance support is prioritizing the issue, and a technician will review it as soon as possible. Reference: {serviceRequestId}.",
                IntentType.FoodOrder => $"I've prepared a room service request for {itemLabel} for room {interpretation.RoomNumber}. Room service operates from 11:00 AM to 10:00 PM, and the kitchen team will confirm the order shortly. Reference: {serviceRequestId}.",
                IntentType.PolicyQuestion when interpretation.RequestedItem?.Contains("late", StringComparison.OrdinalIgnoreCase) == true
                    => $"I've submitted your late checkout request for room {interpretation.RoomNumber}. Late checkout is subject to availability, and the front desk will confirm the final time with you. Reference: {serviceRequestId}.",
                _ => $"I've shared your request with the hotel team for room {interpretation.RoomNumber}. {service?.Name ?? "The service team"} will follow up based on availability {service?.Availability ?? "today"}. Reference: {serviceRequestId}."
            };
        }

        if (relevantServices.Count > 0)
        {
            if (WantsServiceOverview(guestMessage, interpretation))
            {
                var groupedServices = relevantServices
                    .GroupBy(service => service.Category)
                    .OrderBy(group => group.Key)
                    .Select(group => $"{group.Key}: {JoinAsSentence(group.Take(3).Select(service => service.Name).ToArray())}")
                    .Take(4)
                    .ToArray();

                return $"We can help with {string.Join("; ", groupedServices)}. Most housekeeping and maintenance requests can be arranged right away, and front desk items like late checkout depend on availability. Tell me which service you want and I’ll take the next step.";
            }

            var primaryService = SelectPrimaryService(relevantServices, interpretation) ?? relevantServices[0];
            return $"{primaryService.Name} is available {primaryService.Availability}. {primaryService.Description} If you'd like, I can help you submit that request now.";
        }

        var topSnippet = knowledge.FirstOrDefault()?.Text;
        return !string.IsNullOrWhiteSpace(topSnippet)
            ? topSnippet
            : "I can help with that. Could you share a little more detail so I can route it correctly?";
    }

    private async Task PublishWorkflowEventAsync(
        string topic,
        IntegrationEvent integrationEvent,
        string title,
        string description,
        Guid workflowExecutionId,
        object? data,
        CancellationToken cancellationToken)
    {
        await eventBus.PublishAsync(topic, integrationEvent, cancellationToken);
        await workflowStateService.LogEventAsync(integrationEvent, topic, cancellationToken);

        var notificationEvent = IntegrationEventFactory.Create(
            EventTypes.NotificationPrepared,
            integrationEvent.CorrelationId,
            integrationEvent.ChatSessionId,
            integrationEvent.GuestId,
            integrationEvent.RoomNumber,
            new NotificationPreparedPayload(
                workflowExecutionId,
                integrationEvent.EventType,
                title,
                description,
                data));

        await eventBus.PublishAsync(KafkaTopics.NotificationEvents, notificationEvent, cancellationToken);
        await workflowStateService.LogEventAsync(notificationEvent, KafkaTopics.NotificationEvents, cancellationToken);
    }

    private static ServiceRequestKind MapRequestKind(IntentType intent)
        => intent switch
        {
            IntentType.HousekeepingRequest => ServiceRequestKind.Housekeeping,
            IntentType.MaintenanceIssue => ServiceRequestKind.Maintenance,
            IntentType.MenuQuestion or IntentType.FoodOrder => ServiceRequestKind.FoodAndBeverage,
            IntentType.PolicyQuestion or IntentType.FrontDeskQuestion => ServiceRequestKind.FrontDesk,
            _ => ServiceRequestKind.GeneralGuestService
        };

    private static string? ExtractRoomNumber(string text)
    {
        var match = Regex.Match(text, @"room\s*(\d{3,4})", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string? ExtractRequestedItem(string text)
    {
        foreach (var item in new[] { "towels", "bed sheets", "sheets", "pillows", "blankets", "menu", "breakfast", "late checkout", "ac", "tv", "hot water", "salmon", "chicken", "pizza", "salad", "orange juice", "sparkling water" })
        {
            if (text.Contains(item, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        return null;
    }

    private static int? ExtractQuantity(string text)
    {
        return text switch
        {
            var value when value.Contains("two", StringComparison.OrdinalIgnoreCase) => 2,
            var value when value.Contains("three", StringComparison.OrdinalIgnoreCase) => 3,
            var value when value.Contains("four", StringComparison.OrdinalIgnoreCase) => 4,
            _ => ExtractNumericQuantity(text)
        };
    }

    private static string GetMenuFilter(string message)
    {
        var lowered = message.ToLowerInvariant();
        if (ContainsAny(lowered, "salmon", "chicken", "pizza", "salad", "juice", "water"))
        {
            return lowered;
        }

        if (lowered.Contains("breakfast"))
        {
            return "Breakfast";
        }

        if (lowered.Contains("dinner"))
        {
            return "Dinner";
        }

        return "menu";
    }

    private static string BuildServiceSearchQuery(string guestMessage, AgentInterpretation interpretation)
        => string.Join(
            ' ',
            new[]
            {
                guestMessage,
                interpretation.RequestedItem,
                interpretation.Intent switch
                {
                    IntentType.HousekeepingRequest => "housekeeping towels sheets pillows blankets cleaning",
                    IntentType.MaintenanceIssue => "maintenance ac tv hot water lighting",
                    IntentType.PolicyQuestion => "late checkout front desk breakfast wifi parking",
                    IntentType.AmenitiesQuestion => "amenities pool gym parking wifi",
                    IntentType.FrontDeskQuestion => "front desk checkout wifi parking",
                    _ => null
                }
            }.Where(static value => !string.IsNullOrWhiteSpace(value)));

    private static bool IsFoodOrder(string text)
        => text.Contains("order", StringComparison.OrdinalIgnoreCase) ||
           ContainsAny(text, "grilled salmon", "herb chicken", "pizza", "caesar salad", "orange juice", "sparkling water");

    private static bool IsMenuBrowseQuestion(string text)
        => ContainsAny(text, "menu", "room service", "food", "eat", "dinner", "breakfast", "drinks", "hungry");

    private static bool IsServiceOverview(string text)
        => !text.Contains("room service", StringComparison.OrdinalIgnoreCase) &&
           (text.Contains("services", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("service", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("what do you offer", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("what can you do", StringComparison.OrdinalIgnoreCase));

    private static bool ContainsAny(string text, params string[] candidates)
        => candidates.Any(candidate => text.Contains(candidate, StringComparison.OrdinalIgnoreCase));

    private static bool WantsFoodOverview(string guestMessage, AgentInterpretation interpretation)
    {
        if (interpretation.Intent is not IntentType.MenuQuestion)
        {
            return false;
        }

        var lowered = guestMessage.ToLowerInvariant();
        if (HasSpecificMenuSection(lowered))
        {
            return false;
        }

        return ContainsAny(lowered, "what food", "what do you have", "what can i eat", "options", "what's available", "what is available")
               || interpretation.RequestedItem is null or "menu";
    }

    private static bool WantsServiceOverview(string guestMessage, AgentInterpretation interpretation)
        => interpretation.Intent is IntentType.FrontDeskQuestion or IntentType.AmenitiesQuestion &&
           IsServiceOverview(guestMessage.ToLowerInvariant());

    private static bool HasSpecificMenuSection(string text)
        => text.Contains("dinner", StringComparison.OrdinalIgnoreCase)
           || text.Contains("breakfast", StringComparison.OrdinalIgnoreCase)
           || text.Contains("drink", StringComparison.OrdinalIgnoreCase)
           || text.Contains("dessert", StringComparison.OrdinalIgnoreCase)
           || text.Contains("lunch", StringComparison.OrdinalIgnoreCase);

    private static CatalogServiceView? SelectPrimaryService(
        IReadOnlyList<CatalogServiceView> relevantServices,
        AgentInterpretation interpretation)
        => relevantServices.FirstOrDefault(service =>
               !string.IsNullOrWhiteSpace(interpretation.RequestedItem) &&
               (service.Name.Contains(interpretation.RequestedItem, StringComparison.OrdinalIgnoreCase) ||
                service.Description.Contains(interpretation.RequestedItem, StringComparison.OrdinalIgnoreCase)))
           ?? relevantServices.FirstOrDefault(service => interpretation.Intent switch
           {
               IntentType.HousekeepingRequest => service.Category.Contains("Housekeeping", StringComparison.OrdinalIgnoreCase),
               IntentType.MaintenanceIssue => service.Category.Contains("Maintenance", StringComparison.OrdinalIgnoreCase),
               IntentType.PolicyQuestion or IntentType.FrontDeskQuestion => service.Category.Contains("Front Desk", StringComparison.OrdinalIgnoreCase),
               _ => false
           });

    private static string BuildRequestedItemLabel(AgentInterpretation interpretation)
    {
        var requestedItem = interpretation.RequestedItem switch
        {
            null or "" => interpretation.Intent switch
            {
                IntentType.MaintenanceIssue => "the reported room issue",
                IntentType.FoodOrder => "the selected items",
                _ => "the requested service"
            },
            "ac" => "the air conditioning issue",
            _ => interpretation.RequestedItem
        };

        return interpretation.Quantity is > 0
            ? $"{interpretation.Quantity} {requestedItem}"
            : requestedItem;
    }

    private static int? ExtractNumericQuantity(string text)
    {
        foreach (Match match in Regex.Matches(text, @"\b(\d+)\b"))
        {
            if (!int.TryParse(match.Groups[1].Value, out var numericQuantity))
            {
                continue;
            }

            var prefix = text[..match.Index];
            if (prefix.TrimEnd().EndsWith("room", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return numericQuantity;
        }

        return null;
    }

    private static string JoinAsSentence(IReadOnlyList<string> items)
    {
        return items.Count switch
        {
            0 => string.Empty,
            1 => items[0],
            2 => $"{items[0]} and {items[1]}",
            _ => $"{string.Join(", ", items.Take(items.Count - 1))}, and {items[^1]}"
        };
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddAgentCore(this IServiceCollection services)
    {
        services.AddScoped<IAgentWorkflowOrchestrator, AgentWorkflowOrchestrator>();
        return services;
    }
}
