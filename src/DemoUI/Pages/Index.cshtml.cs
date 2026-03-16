using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace DemoUI.Pages;

public sealed class IndexModel(IOptions<DemoApiOptions> demoApiOptions) : PageModel
{
    public string ApiBaseUrl { get; private set; } = string.Empty;
    public string PublicApiBaseUrl { get; private set; } = string.Empty;

    public void OnGet()
    {
        ApiBaseUrl = demoApiOptions.Value.BaseUrl.TrimEnd('/');
        PublicApiBaseUrl = demoApiOptions.Value.PublicBaseUrl.TrimEnd('/');
    }
}
