using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.RequestOrchestrationService;

public interface IWorkflowStateService
{
    Task<ChatSession> GetOrCreateSessionAsync(SendChatMessageRequest request, CancellationToken cancellationToken = default);

    Task<ChatMessage> AddGuestMessageAsync(Guid chatSessionId, string content, string correlationId, CancellationToken cancellationToken = default);

    Task<ChatMessage> AddAssistantMessageAsync(Guid chatSessionId, string content, string correlationId, CancellationToken cancellationToken = default);

    Task<WorkflowExecution> CreateWorkflowAsync(
        Guid chatSessionId,
        Guid chatMessageId,
        string correlationId,
        CancellationToken cancellationToken = default);

    Task LogStepAsync(
        Guid workflowExecutionId,
        string stepName,
        string stepType,
        object payload,
        CancellationToken cancellationToken = default);

    Task<ServiceRequest> CreateServiceRequestAsync(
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
        CancellationToken cancellationToken = default);

    Task CompleteWorkflowAsync(
        Guid workflowExecutionId,
        WorkflowStatus status,
        IntentType intent,
        AgentActionType action,
        UrgencyLevel urgency,
        string? roomNumber,
        string? requestSummary,
        string finalResponse,
        CancellationToken cancellationToken = default);

    Task<bool> HasProcessedEventAsync(string eventId, string consumerGroup, CancellationToken cancellationToken = default);

    Task MarkEventProcessedAsync(string eventId, string topic, string consumerGroup, CancellationToken cancellationToken = default);

    Task LogEventAsync(IntegrationEvent integrationEvent, string topic, CancellationToken cancellationToken = default);

    Task<ChatSessionView?> GetChatSessionViewAsync(Guid chatSessionId, CancellationToken cancellationToken = default);

    Task<WorkflowExecutionSummaryView?> GetWorkflowViewAsync(Guid workflowExecutionId, CancellationToken cancellationToken = default);

    Task<ServiceRequestView?> GetServiceRequestViewAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<DemoExecutionView?> GetDemoExecutionViewAsync(Guid workflowExecutionId, CancellationToken cancellationToken = default);
}
