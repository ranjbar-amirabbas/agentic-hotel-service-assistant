using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.VectorStore;

public static class DependencyInjection
{
    public static IServiceCollection AddVectorStore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VectorStoreOptions>(configuration.GetSection(VectorStoreOptions.SectionName));
        services.AddHttpClient<IVectorStore, QdrantVectorStore>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<VectorStoreOptions>>().Value;
            client.BaseAddress = new Uri(options.QdrantEndpoint);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}
