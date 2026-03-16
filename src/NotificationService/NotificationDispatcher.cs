using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.Realtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HotelGuestAgenticSupportPlatform.NotificationService;

public interface INotificationDispatcher
{
    Task DispatchAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

public sealed class NotificationDispatcher(
    IRealtimeNotifier realtimeNotifier,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    public async Task DispatchAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var payload = integrationEvent.DeserializePayload<NotificationPreparedPayload>();
        var update = new DemoWorkflowUpdate(
            integrationEvent.ChatSessionId,
            payload.WorkflowExecutionId,
            integrationEvent.CorrelationId,
            payload.EventType,
            payload.Title,
            payload.Description,
            payload.Data,
            integrationEvent.OccurredAtUtc);

        await realtimeNotifier.NotifySessionAsync(integrationEvent.ChatSessionId, update, cancellationToken);
        logger.LogInformation(
            "Realtime notification sent for session {ChatSessionId} and event {EventType}.",
            integrationEvent.ChatSessionId,
            integrationEvent.EventType);
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationServices(this IServiceCollection services)
    {
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        return services;
    }
}
