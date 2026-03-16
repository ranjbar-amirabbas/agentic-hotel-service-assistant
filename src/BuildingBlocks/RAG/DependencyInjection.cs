using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.RAG;

public static class DependencyInjection
{
    public static IServiceCollection AddPlatformRag(this IServiceCollection services)
    {
        services.AddSingleton<MarkdownKnowledgeParser>();
        services.AddScoped<IRagPipeline, RagPipeline>();
        return services;
    }
}
