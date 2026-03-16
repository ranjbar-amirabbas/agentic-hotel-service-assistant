using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.KnowledgeService;
using HotelGuestAgenticSupportPlatform.Persistence;
using Microsoft.Extensions.Options;

namespace KnowledgeIngestionWorker;

public sealed class Worker(
    IServiceProvider serviceProvider,
    IOptions<KnowledgeIngestionOptions> options,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                await scope.ServiceProvider.InitializeHotelDatabaseAsync(stoppingToken);

                var knowledgeService = scope.ServiceProvider.GetRequiredService<IKnowledgeService>();
                var sourcePath = ResolveSourcePath(options.Value.SourcePath);
                var ingested = await knowledgeService.IngestDirectoryAsync(sourcePath, stoppingToken);

                logger.LogInformation("Knowledge ingestion completed with {ChunkCount} chunks.", ingested);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Knowledge ingestion failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }

    private static string ResolveSourcePath(string sourcePath)
        => Path.IsPathRooted(sourcePath)
            ? sourcePath
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", sourcePath));
}
