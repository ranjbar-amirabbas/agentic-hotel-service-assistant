using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.ServiceCatalogService;

public sealed class ServiceCatalogQueries(HotelDbContext dbContext) : IServiceCatalogQueries
{
    public async Task<IReadOnlyList<CatalogServiceView>> GetServicesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.HotelServices
            .Include(x => x.ServiceCategory)
            .OrderBy(x => x.ServiceCategory!.Name)
            .ThenBy(x => x.Name)
            .Select(x => new CatalogServiceView(
                x.Id,
                x.ServiceCategory!.Name,
                x.Code,
                x.Name,
                x.Description,
                x.RequiresRoomNumber,
                x.IsAvailable,
                x.IsAlwaysAvailable
                    ? "24/7"
                    : $"{x.AvailableFromLocal:HH\\:mm} - {x.AvailableUntilLocal:HH\\:mm}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MenuItemView>> GetMenuAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.MenuItems
            .OrderBy(x => x.Section)
            .ThenBy(x => x.Name)
            .Select(x => new MenuItemView(x.Id, x.Section, x.Name, x.Description, x.Price, x.IsAvailable))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MenuItemView>> SearchMenuAsync(string query, CancellationToken cancellationToken = default)
    {
        var terms = TokenizeQuery(query);

        return await dbContext.MenuItems
            .Where(x =>
                !terms.Any() ||
                terms.Any(term =>
                    x.Name.ToLower().Contains(term) ||
                    x.Description.ToLower().Contains(term) ||
                    x.Section.ToLower().Contains(term)))
            .OrderBy(x => x.Section)
            .ThenBy(x => x.Name)
            .Select(x => new MenuItemView(x.Id, x.Section, x.Name, x.Description, x.Price, x.IsAvailable))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogServiceView>> SearchServicesAsync(string query, CancellationToken cancellationToken = default)
    {
        var terms = TokenizeQuery(query);

        return await dbContext.HotelServices
            .Include(x => x.ServiceCategory)
            .Where(x =>
                !terms.Any() ||
                terms.Any(term =>
                    x.Name.ToLower().Contains(term) ||
                    x.Code.ToLower().Contains(term) ||
                    x.Description.ToLower().Contains(term) ||
                    x.ServiceCategory!.Name.ToLower().Contains(term)))
            .OrderBy(x => x.ServiceCategory!.Name)
            .ThenBy(x => x.Name)
            .Select(x => new CatalogServiceView(
                x.Id,
                x.ServiceCategory!.Name,
                x.Code,
                x.Name,
                x.Description,
                x.RequiresRoomNumber,
                x.IsAvailable,
                x.IsAlwaysAvailable
                    ? "24/7"
                    : $"{x.AvailableFromLocal:HH\\:mm} - {x.AvailableUntilLocal:HH\\:mm}"))
            .ToListAsync(cancellationToken);
    }

    private static string[] TokenizeQuery(string query)
        => query
            .ToLowerInvariant()
            .Split([' ', ',', '.', '?', '!', '-', ':', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(term => term.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogServices(this IServiceCollection services)
    {
        services.AddScoped<IServiceCatalogQueries, ServiceCatalogQueries>();
        return services;
    }
}
