using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.EventBus;

public static class DependencyInjection
{
    public static IServiceCollection AddKafkaEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));
        services.AddSingleton<IEventBus, KafkaEventBus>();
        services.AddHostedService<KafkaTopicProvisionerService>();
        return services;
    }
}
