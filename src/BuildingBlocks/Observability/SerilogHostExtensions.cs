using Microsoft.Extensions.Hosting;
using Serilog;

namespace HotelGuestAgenticSupportPlatform.Observability;

public static class SerilogHostExtensions
{
    public static IHostBuilder UsePlatformSerilog(this IHostBuilder hostBuilder)
        => hostBuilder.UseSerilog((context, services, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .WriteTo.Console();
        });
}
