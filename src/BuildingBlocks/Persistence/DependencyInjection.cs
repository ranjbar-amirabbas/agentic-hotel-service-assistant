using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddHotelPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        var provider = configuration["DatabaseProvider"]
            ?? configuration[$"{DatabaseOptions.SectionName}:Provider"]
            ?? "PostgreSql";

        var postgreSql = configuration.GetConnectionString("PostgreSql");
        var sqlServer = configuration.GetConnectionString("SqlServer");
        var inMemory = configuration.GetConnectionString("InMemory") ?? "hotel_support_tests";

        services.AddDbContext<HotelDbContext>(options =>
        {
            if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            {
                options.UseInMemoryDatabase(inMemory);
            }
            else if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlServer(sqlServer, builder => builder.EnableRetryOnFailure());
            }
            else
            {
                options.UseNpgsql(postgreSql);
            }
        });

        services.AddHealthChecks();
        services.AddScoped<HotelDbSeeder>();
        return services;
    }
}
