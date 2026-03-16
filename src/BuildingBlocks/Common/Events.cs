using System.Text.Json;

namespace HotelGuestAgenticSupportPlatform.Common;

public static class KafkaTopics
{
    public const string GuestChatEvents = "guest-chat-events";
    public const string AgentWorkflowEvents = "agent-workflow-events";
    public const string ServiceRequestEvents = "service-request-events";
    public const string NotificationEvents = "notification-events";
    public const string DeadLetterEvents = "dead-letter-events";
}

public static class EventTypes
{
    public const string GuestMessageReceived = nameof(GuestMessageReceived);
    public const string GuestIntentClassified = nameof(GuestIntentClassified);
    public const string KnowledgeRetrieved = nameof(KnowledgeRetrieved);
    public const string ServiceRequestCreated = nameof(ServiceRequestCreated);
    public const string MaintenanceRequestCreated = nameof(MaintenanceRequestCreated);
    public const string HousekeepingRequestCreated = nameof(HousekeepingRequestCreated);
    public const string MenuRequested = nameof(MenuRequested);
    public const string HumanEscalationRequested = nameof(HumanEscalationRequested);
    public const string GuestResponseGenerated = nameof(GuestResponseGenerated);
    public const string NotificationPrepared = nameof(NotificationPrepared);
    public const string DeadLetterPublished = nameof(DeadLetterPublished);
}

public sealed record IntegrationEvent(
    string EventId,
    string EventType,
    DateTime OccurredAtUtc,
    string CorrelationId,
    Guid ChatSessionId,
    Guid? GuestId,
    string? RoomNumber,
    JsonElement Payload)
{
    public T DeserializePayload<T>()
        => JsonSerializer.Deserialize<T>(Payload.GetRawText(), JsonDefaults.Options)
           ?? throw new InvalidOperationException($"Unable to deserialize payload for {EventType}.");
}

public static class IntegrationEventFactory
{
    public static IntegrationEvent Create<T>(
        string eventType,
        string correlationId,
        Guid chatSessionId,
        Guid? guestId,
        string? roomNumber,
        T payload)
    {
        return new IntegrationEvent(
            Guid.NewGuid().ToString("N"),
            eventType,
            DateTime.UtcNow,
            correlationId,
            chatSessionId,
            guestId,
            roomNumber,
            JsonSerializer.SerializeToElement(payload, JsonDefaults.Options));
    }
}

public sealed record GuestMessageReceivedPayload(
    Guid ChatMessageId,
    string GuestName,
    string Message,
    string? RoomNumber);

public sealed record GuestIntentClassifiedPayload(
    IntentType Intent,
    UrgencyLevel Urgency,
    AgentActionType SuggestedAction,
    string? RoomNumber,
    string? RequestedItem,
    int? Quantity,
    bool NeedsClarification,
    string? ClarificationQuestion,
    string Summary,
    IReadOnlyDictionary<string, string?> Entities);

public sealed record KnowledgeRetrievedPayload(
    string Query,
    IReadOnlyList<KnowledgeSnippet> Snippets);

public sealed record ServiceRequestCreatedPayload(
    Guid ServiceRequestId,
    ServiceRequestKind Kind,
    string Summary,
    string Details,
    string? RoomNumber,
    UrgencyLevel Urgency);

public sealed record GuestResponseGeneratedPayload(
    Guid WorkflowExecutionId,
    string Response,
    AgentActionType Action,
    IntentType Intent,
    string? RoomNumber,
    Guid? ServiceRequestId);

public sealed record NotificationPreparedPayload(
    Guid? WorkflowExecutionId,
    string EventType,
    string Title,
    string Description,
    object? Data);

public sealed record DeadLetterEventPayload(
    IntegrationEvent FailedEvent,
    string ConsumerGroup,
    string Error);
