using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.EventBus;

public interface IEventBus
{
    Task PublishAsync(string topic, IntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
