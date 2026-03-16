using System.Text.Json;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.RequestOrchestrationService;

public sealed class WorkflowStateService(HotelDbContext dbContext) : IWorkflowStateService
{
    public async Task<ChatSession> GetOrCreateSessionAsync(SendChatMessageRequest request, CancellationToken cancellationToken = default)
    {
        if (request.ChatSessionId.HasValue)
        {
            var existing = await dbContext.ChatSessions
                .Include(x => x.Guest)
                .SingleOrDefaultAsync(x => x.Id == request.ChatSessionId, cancellationToken);

            if (existing is not null)
            {
                if (!string.IsNullOrWhiteSpace(request.RoomNumber))
                {
                    existing.RoomNumber = request.RoomNumber;
                }

                existing.LastMessageAtUtc = DateTime.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
                return existing;
            }
        }

        Guest? guest = null;
        if (request.GuestId.HasValue)
        {
            guest = await dbContext.Guests.SingleOrDefaultAsync(x => x.Id == request.GuestId, cancellationToken);
        }

        if (guest is null)
        {
            guest = new Guest
            {
                Id = request.GuestId ?? Guid.NewGuid(),
                ExternalReference = $"GUEST-{DateTime.UtcNow:yyyyMMddHHmmss}",
                FullName = string.IsNullOrWhiteSpace(request.GuestName) ? "Walk-in Guest" : request.GuestName,
                CreatedAtUtc = DateTime.UtcNow
            };

            dbContext.Guests.Add(guest);
        }

        var session = new ChatSession
        {
            Id = Guid.NewGuid(),
            GuestId = guest.Id,
            RoomNumber = request.RoomNumber,
            CreatedAtUtc = DateTime.UtcNow,
            LastMessageAtUtc = DateTime.UtcNow
        };

        dbContext.ChatSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return session;
    }

    public Task<ChatMessage> AddGuestMessageAsync(Guid chatSessionId, string content, string correlationId, CancellationToken cancellationToken = default)
        => AddMessageAsync(chatSessionId, MessageAuthorRole.Guest, content, correlationId, cancellationToken);

    public Task<ChatMessage> AddAssistantMessageAsync(Guid chatSessionId, string content, string correlationId, CancellationToken cancellationToken = default)
        => AddMessageAsync(chatSessionId, MessageAuthorRole.Assistant, content, correlationId, cancellationToken);

    public async Task<WorkflowExecution> CreateWorkflowAsync(
        Guid chatSessionId,
        Guid chatMessageId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var workflow = new WorkflowExecution
        {
            Id = Guid.NewGuid(),
            ChatSessionId = chatSessionId,
            ChatMessageId = chatMessageId,
            CorrelationId = correlationId,
            Status = WorkflowStatus.Running,
            DetectedIntent = IntentType.Unknown,
            FinalAction = AgentActionType.Answer,
            Urgency = UrgencyLevel.Low,
            StartedAtUtc = DateTime.UtcNow
        };

        dbContext.WorkflowExecutions.Add(workflow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return workflow;
    }

    public async Task LogStepAsync(
        Guid workflowExecutionId,
        string stepName,
        string stepType,
        object payload,
        CancellationToken cancellationToken = default)
    {
        dbContext.ExecutionLogEntries.Add(
            new ExecutionLogEntry
            {
                Id = Guid.NewGuid(),
                WorkflowExecutionId = workflowExecutionId,
                StepName = stepName,
                StepType = stepType,
                DataJson = JsonSerializer.Serialize(payload, JsonDefaults.Options),
                OccurredAtUtc = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ServiceRequest> CreateServiceRequestAsync(
        Guid chatSessionId,
        Guid workflowExecutionId,
        string correlationId,
        ServiceRequestKind kind,
        string summary,
        string details,
        string? requestedItem,
        int? quantity,
        string? roomNumber,
        UrgencyLevel urgency,
        CancellationToken cancellationToken = default)
    {
        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            ChatSessionId = chatSessionId,
            WorkflowExecutionId = workflowExecutionId,
            CorrelationId = correlationId,
            Kind = kind,
            Status = ServiceRequestStatus.Confirmed,
            Summary = summary,
            Details = details,
            RequestedItem = requestedItem,
            Quantity = quantity,
            RoomNumber = roomNumber,
            Urgency = urgency,
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.ServiceRequests.Add(request);
        await dbContext.SaveChangesAsync(cancellationToken);
        return request;
    }

    public async Task CompleteWorkflowAsync(
        Guid workflowExecutionId,
        WorkflowStatus status,
        IntentType intent,
        AgentActionType action,
        UrgencyLevel urgency,
        string? roomNumber,
        string? requestSummary,
        string finalResponse,
        CancellationToken cancellationToken = default)
    {
        var workflow = await dbContext.WorkflowExecutions.SingleAsync(x => x.Id == workflowExecutionId, cancellationToken);
        workflow.Status = status;
        workflow.DetectedIntent = intent;
        workflow.FinalAction = action;
        workflow.Urgency = urgency;
        workflow.RoomNumber = roomNumber;
        workflow.RequestSummary = requestSummary;
        workflow.FinalResponse = finalResponse;
        workflow.CompletedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasProcessedEventAsync(string eventId, string consumerGroup, CancellationToken cancellationToken = default)
        => dbContext.ProcessedEvents.AnyAsync(
            x => x.EventId == eventId && x.ConsumerGroup == consumerGroup,
            cancellationToken);

    public async Task MarkEventProcessedAsync(string eventId, string topic, string consumerGroup, CancellationToken cancellationToken = default)
    {
        dbContext.ProcessedEvents.Add(
            new ProcessedEvent
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                Topic = topic,
                ConsumerGroup = consumerGroup,
                ProcessedAtUtc = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LogEventAsync(IntegrationEvent integrationEvent, string topic, CancellationToken cancellationToken = default)
    {
        dbContext.EventLogRecords.Add(
            new EventLogRecord
            {
                Id = Guid.NewGuid(),
                EventId = integrationEvent.EventId,
                EventType = integrationEvent.EventType,
                Topic = topic,
                CorrelationId = integrationEvent.CorrelationId,
                ChatSessionId = integrationEvent.ChatSessionId,
                RoomNumber = integrationEvent.RoomNumber,
                PayloadJson = integrationEvent.Payload.GetRawText(),
                OccurredAtUtc = integrationEvent.OccurredAtUtc
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ChatSessionView?> GetChatSessionViewAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
    {
        var session = await dbContext.ChatSessions
            .Include(x => x.Guest)
            .Include(x => x.Messages)
            .Include(x => x.WorkflowExecutions)
            .SingleOrDefaultAsync(x => x.Id == chatSessionId, cancellationToken);

        if (session is null)
        {
            return null;
        }

        return new ChatSessionView(
            session.Id,
            session.GuestId,
            session.Guest?.FullName,
            session.RoomNumber,
            session.Messages
                .OrderBy(x => x.SentAtUtc)
                .Select(x => new ChatMessageView(x.Id, x.AuthorRole, x.Content, x.CorrelationId, x.SentAtUtc))
                .ToArray(),
            session.WorkflowExecutions
                .OrderByDescending(x => x.StartedAtUtc)
                .Select(MapWorkflowSummary)
                .ToArray());
    }

    public async Task<WorkflowExecutionSummaryView?> GetWorkflowViewAsync(Guid workflowExecutionId, CancellationToken cancellationToken = default)
    {
        var workflow = await dbContext.WorkflowExecutions.SingleOrDefaultAsync(x => x.Id == workflowExecutionId, cancellationToken);
        return workflow is null ? null : MapWorkflowSummary(workflow);
    }

    public async Task<ServiceRequestView?> GetServiceRequestViewAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        var request = await dbContext.ServiceRequests.SingleOrDefaultAsync(x => x.Id == serviceRequestId, cancellationToken);
        return request is null ? null : MapServiceRequest(request);
    }

    public async Task<DemoExecutionView?> GetDemoExecutionViewAsync(Guid workflowExecutionId, CancellationToken cancellationToken = default)
    {
        var workflow = await dbContext.WorkflowExecutions
            .Include(x => x.Logs)
            .SingleOrDefaultAsync(x => x.Id == workflowExecutionId, cancellationToken);

        if (workflow is null)
        {
            return null;
        }

        var serviceRequest = await dbContext.ServiceRequests
            .Where(x => x.WorkflowExecutionId == workflowExecutionId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var events = await dbContext.EventLogRecords
            .Where(x => x.CorrelationId == workflow.CorrelationId)
            .OrderBy(x => x.OccurredAtUtc)
            .Select(x => new KafkaEventView(x.EventId, x.EventType, x.CorrelationId, x.OccurredAtUtc, x.PayloadJson))
            .ToListAsync(cancellationToken);

        var knowledge = workflow.Logs
            .Where(x => x.StepType == "knowledge")
            .SelectMany(x =>
                JsonSerializer.Deserialize<List<KnowledgeSnippet>>(x.DataJson, JsonDefaults.Options) ?? [])
            .ToArray();

        return new DemoExecutionView(
            workflow.Id,
            workflow.Status,
            workflow.DetectedIntent,
            workflow.FinalAction,
            workflow.RoomNumber,
            workflow.Urgency,
            workflow.FinalResponse,
            knowledge,
            workflow.Logs
                .OrderBy(x => x.OccurredAtUtc)
                .Select(x => new ExecutionLogView(x.StepName, x.StepType, x.DataJson, x.OccurredAtUtc))
                .ToArray(),
            events,
            serviceRequest is null ? null : MapServiceRequest(serviceRequest));
    }

    private async Task<ChatMessage> AddMessageAsync(
        Guid chatSessionId,
        MessageAuthorRole authorRole,
        string content,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.ChatSessions.SingleAsync(x => x.Id == chatSessionId, cancellationToken);
        session.LastMessageAtUtc = DateTime.UtcNow;

        var message = new ChatMessage
        {
            Id = Guid.NewGuid(),
            ChatSessionId = chatSessionId,
            AuthorRole = authorRole,
            Content = content,
            CorrelationId = correlationId,
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);
        return message;
    }

    private static WorkflowExecutionSummaryView MapWorkflowSummary(WorkflowExecution workflow)
        => new(
            workflow.Id,
            workflow.Status,
            workflow.DetectedIntent,
            workflow.FinalAction,
            workflow.Urgency,
            workflow.RoomNumber,
            workflow.FinalResponse,
            workflow.StartedAtUtc,
            workflow.CompletedAtUtc);

    private static ServiceRequestView MapServiceRequest(ServiceRequest request)
        => new(
            request.Id,
            request.Kind,
            request.Status,
            request.Summary,
            request.Details,
            request.RoomNumber,
            request.RequestedItem,
            request.Quantity,
            request.Urgency,
            request.CreatedAtUtc);
}

public static class DependencyInjection
{
    public static IServiceCollection AddRequestOrchestration(this IServiceCollection services)
    {
        services.AddScoped<IWorkflowStateService, WorkflowStateService>();
        return services;
    }
}
