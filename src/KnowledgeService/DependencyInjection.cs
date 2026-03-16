using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.KnowledgeService;

public static class DependencyInjection
{
    public static IServiceCollection AddKnowledgeServices(this IServiceCollection services)
    {
        services.AddScoped<IKnowledgeService, KnowledgeService>();
        return services;
    }
}
