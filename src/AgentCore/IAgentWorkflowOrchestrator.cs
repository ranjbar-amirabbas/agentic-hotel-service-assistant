using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.AgentCore;

public interface IAgentWorkflowOrchestrator
{
    Task<AgentExecutionResult> ProcessGuestMessageAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default);
}
