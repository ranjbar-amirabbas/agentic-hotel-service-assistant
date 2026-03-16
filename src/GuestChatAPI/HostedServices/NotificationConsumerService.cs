using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.NotificationService;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using Microsoft.Extensions.Options;

namespace GuestChatAPI.HostedServices;

public sealed class NotificationConsumerService(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    IEventBus eventBus,
    ILogger<NotificationConsumerService> logger)
    : KafkaBackgroundConsumerService(options, eventBus, logger)
{
    protected override string Topic => KafkaTopics.NotificationEvents;
    protected override string ConsumerGroupSuffix => "notifications";

    protected override async Task HandleEventAsync(
        IntegrationEvent integrationEvent,
        string consumerGroup,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var stateService = scope.ServiceProvider.GetRequiredService<IWorkflowStateService>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationDispatcher>();

        if (await stateService.HasProcessedEventAsync(integrationEvent.EventId, consumerGroup, cancellationToken))
        {
            return;
        }

        try
        {
            await stateService.LogEventAsync(integrationEvent, Topic, cancellationToken);
            await dispatcher.DispatchAsync(integrationEvent, cancellationToken);
            await stateService.MarkEventProcessedAsync(integrationEvent.EventId, Topic, consumerGroup, cancellationToken);
        }
        catch (Exception exception)
        {
            await PublishDeadLetterAsync(integrationEvent, consumerGroup, exception, cancellationToken);
            throw;
        }
    }
}
