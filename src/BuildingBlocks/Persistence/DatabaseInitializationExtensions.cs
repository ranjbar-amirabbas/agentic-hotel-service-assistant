using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.Persistence;

public static class DatabaseInitializationExtensions
{
    public static async Task InitializeHotelDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<HotelDbSeeder>();
        await seeder.SeedAsync(cancellationToken);
    }
}
