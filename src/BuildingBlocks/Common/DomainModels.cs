using System.Text.Json;

namespace HotelGuestAgenticSupportPlatform.Common;

public enum MessageAuthorRole
{
    Guest = 1,
    Assistant = 2,
    System = 3
}

public enum IntentType
{
    Unknown = 0,
    HousekeepingRequest = 1,
    MaintenanceIssue = 2,
    MenuQuestion = 3,
    FoodOrder = 4,
    PolicyQuestion = 5,
    AmenitiesQuestion = 6,
    FrontDeskQuestion = 7,
    HumanEscalation = 8
}

public enum UrgencyLevel
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum AgentActionType
{
    Answer = 1,
    AskClarification = 2,
    CreateServiceRequest = 3,
    EscalateToHuman = 4
}

public enum ServiceRequestKind
{
    Housekeeping = 1,
    Maintenance = 2,
    FoodAndBeverage = 3,
    FrontDesk = 4,
    GeneralGuestService = 5
}

public enum ServiceRequestStatus
{
    Pending = 1,
    Confirmed = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    Escalated = 6
}

public enum WorkflowStatus
{
    Received = 1,
    Running = 2,
    WaitingForClarification = 3,
    Completed = 4,
    Failed = 5
}

public sealed class Guest
{
    public Guid Id { get; set; }
    public string ExternalReference { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PreferredLanguage { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<ChatSession> ChatSessions { get; set; } = [];
}

public sealed class Room
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string FloorLabel { get; set; } = string.Empty;
    public bool IsOccupied { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class ChatSession
{
    public Guid Id { get; set; }
    public Guid? GuestId { get; set; }
    public Guest? Guest { get; set; }
    public string? RoomNumber { get; set; }
    public string Channel { get; set; } = "WebChat";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastMessageAtUtc { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
    public List<WorkflowExecution> WorkflowExecutions { get; set; } = [];
}

public sealed class ChatMessage
{
    public Guid Id { get; set; }
    public Guid ChatSessionId { get; set; }
    public ChatSession? ChatSession { get; set; }
    public MessageAuthorRole AuthorRole { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
    public string MessageType { get; set; } = "Text";
}

public sealed class ServiceCategory
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<HotelService> Services { get; set; } = [];
}

public sealed class HotelService
{
    public Guid Id { get; set; }
    public Guid ServiceCategoryId { get; set; }
    public ServiceCategory? ServiceCategory { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool RequiresRoomNumber { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsAlwaysAvailable { get; set; }
    public TimeOnly? AvailableFromLocal { get; set; }
    public TimeOnly? AvailableUntilLocal { get; set; }
    public decimal? BasePrice { get; set; }
}

public sealed class MenuItem
{
    public Guid Id { get; set; }
    public string Section { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class ServiceRequest
{
    public Guid Id { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid WorkflowExecutionId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public ServiceRequestKind Kind { get; set; }
    public ServiceRequestStatus Status { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public string? RequestedItem { get; set; }
    public int? Quantity { get; set; }
    public UrgencyLevel Urgency { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
}

public sealed class WorkflowExecution
{
    public Guid Id { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid ChatMessageId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public WorkflowStatus Status { get; set; }
    public IntentType DetectedIntent { get; set; }
    public AgentActionType FinalAction { get; set; }
    public UrgencyLevel Urgency { get; set; }
    public string? RoomNumber { get; set; }
    public string? RequestSummary { get; set; }
    public string? FinalResponse { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public List<ExecutionLogEntry> Logs { get; set; } = [];
}

public sealed class ExecutionLogEntry
{
    public Guid Id { get; set; }
    public Guid WorkflowExecutionId { get; set; }
    public WorkflowExecution? WorkflowExecution { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string StepType { get; set; } = string.Empty;
    public string DataJson { get; set; } = "{}";
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class ProcessedEvent
{
    public Guid Id { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string ConsumerGroup { get; set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; set; }
}

public sealed class EventLogRecord
{
    public Guid Id { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public Guid ChatSessionId { get; set; }
    public string? RoomNumber { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class KnowledgeDocument
{
    public Guid Id { get; set; }
    public string SourcePath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TagsCsv { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public DateTime IngestedAtUtc { get; set; }
}

public sealed record AgentInterpretation(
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

public sealed record KnowledgeSnippet(
    string Id,
    string Title,
    string SourcePath,
    string Text,
    double Score,
    IReadOnlyList<string> Tags);

public sealed record AgentExecutionResult(
    Guid WorkflowExecutionId,
    Guid ChatSessionId,
    string CorrelationId,
    IntentType Intent,
    UrgencyLevel Urgency,
    AgentActionType Action,
    string FinalResponse,
    string? RoomNumber,
    Guid? ServiceRequestId,
    IReadOnlyList<KnowledgeSnippet> KnowledgeSnippets);

public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };
}
