using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.ServiceCatalogService;

public interface IServiceCatalogQueries
{
    Task<IReadOnlyList<CatalogServiceView>> GetServicesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItemView>> GetMenuAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItemView>> SearchMenuAsync(string query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CatalogServiceView>> SearchServicesAsync(string query, CancellationToken cancellationToken = default);
}
