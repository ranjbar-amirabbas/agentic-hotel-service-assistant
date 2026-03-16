namespace HotelGuestAgenticSupportPlatform.Common;

public sealed record SendChatMessageRequest(
    Guid? ChatSessionId,
    Guid? GuestId,
    string GuestName,
    string? RoomNumber,
    string Message);

public sealed record ChatMessageAcceptedResponse(
    Guid ChatSessionId,
    Guid ChatMessageId,
    string CorrelationId,
    DateTime AcceptedAtUtc);

public sealed record ChatMessageView(
    Guid Id,
    MessageAuthorRole AuthorRole,
    string Content,
    string CorrelationId,
    DateTime SentAtUtc);

public sealed record WorkflowExecutionSummaryView(
    Guid Id,
    WorkflowStatus Status,
    IntentType Intent,
    AgentActionType Action,
    UrgencyLevel Urgency,
    string? RoomNumber,
    string? FinalResponse,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record ChatSessionView(
    Guid Id,
    Guid? GuestId,
    string? GuestName,
    string? RoomNumber,
    IReadOnlyList<ChatMessageView> Messages,
    IReadOnlyList<WorkflowExecutionSummaryView> Workflows);

public sealed record ExecutionLogView(
    string StepName,
    string StepType,
    string DataJson,
    DateTime OccurredAtUtc);

public sealed record ServiceRequestView(
    Guid Id,
    ServiceRequestKind Kind,
    ServiceRequestStatus Status,
    string Summary,
    string Details,
    string? RoomNumber,
    string? RequestedItem,
    int? Quantity,
    UrgencyLevel Urgency,
    DateTime CreatedAtUtc);

public sealed record DemoExecutionView(
    Guid WorkflowExecutionId,
    WorkflowStatus Status,
    IntentType Intent,
    AgentActionType Action,
    string? RoomNumber,
    UrgencyLevel Urgency,
    string? FinalResponse,
    IReadOnlyList<KnowledgeSnippet> Knowledge,
    IReadOnlyList<ExecutionLogView> Logs,
    IReadOnlyList<KafkaEventView> Events,
    ServiceRequestView? ServiceRequest);

public sealed record KafkaEventView(
    string EventId,
    string EventType,
    string CorrelationId,
    DateTime OccurredAtUtc,
    string PayloadJson);

public sealed record KnowledgeSearchResponse(
    string Query,
    IReadOnlyList<KnowledgeSnippet> Results);

public sealed record CatalogServiceView(
    Guid Id,
    string Category,
    string Code,
    string Name,
    string Description,
    bool RequiresRoomNumber,
    bool IsAvailable,
    string Availability);

public sealed record MenuItemView(
    Guid Id,
    string Section,
    string Name,
    string Description,
    decimal Price,
    bool IsAvailable);

public sealed record DemoWorkflowUpdate(
    Guid ChatSessionId,
    Guid? WorkflowExecutionId,
    string CorrelationId,
    string EventType,
    string Title,
    string Description,
    object? Data,
    DateTime OccurredAtUtc);
