using HotelGuestAgenticSupportPlatform.AgentCore;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using Microsoft.Extensions.Options;

namespace GuestChatAPI.HostedServices;

public sealed class WorkflowConsumerService(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    IEventBus eventBus,
    ILogger<WorkflowConsumerService> logger)
    : KafkaBackgroundConsumerService(options, eventBus, logger)
{
    protected override string Topic => KafkaTopics.GuestChatEvents;
    protected override string ConsumerGroupSuffix => "workflow";

    protected override async Task HandleEventAsync(
        IntegrationEvent integrationEvent,
        string consumerGroup,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var stateService = scope.ServiceProvider.GetRequiredService<IWorkflowStateService>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IAgentWorkflowOrchestrator>();

        if (await stateService.HasProcessedEventAsync(integrationEvent.EventId, consumerGroup, cancellationToken))
        {
            return;
        }

        try
        {
            await stateService.LogEventAsync(integrationEvent, Topic, cancellationToken);
            await orchestrator.ProcessGuestMessageAsync(integrationEvent, cancellationToken);
            await stateService.MarkEventProcessedAsync(integrationEvent.EventId, Topic, consumerGroup, cancellationToken);
        }
        catch (Exception exception)
        {
            await PublishDeadLetterAsync(integrationEvent, consumerGroup, exception, cancellationToken);
            throw;
        }
    }
}
