using System.Security.Cryptography;
using System.Text;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.RAG;
using HotelGuestAgenticSupportPlatform.VectorStore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.KnowledgeService;

public sealed class KnowledgeService(
    HotelDbContext dbContext,
    IRagPipeline ragPipeline,
    ILlmClient llmClient,
    IVectorStore vectorStore,
    IOptions<VectorStoreOptions> vectorOptions,
    ILogger<KnowledgeService> logger) : IKnowledgeService
{
    private readonly HotelDbContext _dbContext = dbContext;
    private readonly IRagPipeline _ragPipeline = ragPipeline;
    private readonly ILlmClient _llmClient = llmClient;
    private readonly IVectorStore _vectorStore = vectorStore;
    private readonly VectorStoreOptions _vectorOptions = vectorOptions.Value;
    private readonly ILogger<KnowledgeService> _logger = logger;

    public Task<IReadOnlyList<KnowledgeSnippet>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default)
        => _ragPipeline.SearchAsync(query, limit, cancellationToken);

    public async Task<int> IngestDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        var chunks = await _ragPipeline.ChunkDirectoryAsync(directoryPath, cancellationToken);
        await _vectorStore.EnsureCollectionAsync(_vectorOptions.EmbeddingDimensions, cancellationToken);

        var points = new List<VectorPoint>();
        var documents = new Dictionary<string, KnowledgeDocument>(StringComparer.OrdinalIgnoreCase);

        foreach (var chunk in chunks)
        {
            var embedding = await _llmClient.CreateEmbeddingAsync(chunk.Text, cancellationToken);
            points.Add(
                new VectorPoint(
                    chunk.Id,
                    embedding,
                    new Dictionary<string, object?>
                    {
                        ["title"] = chunk.Title,
                        ["sourcePath"] = chunk.SourcePath,
                        ["text"] = chunk.Text,
                        ["tags"] = string.Join(",", chunk.Tags)
                    }));

            if (!documents.ContainsKey(chunk.SourcePath))
            {
                documents[chunk.SourcePath] = new KnowledgeDocument
                {
                    Id = Guid.NewGuid(),
                    SourcePath = chunk.SourcePath,
                    Title = chunk.Title,
                    TagsCsv = string.Join(",", chunk.Tags),
                    ContentHash = ComputeHash(File.ReadAllText(chunk.SourcePath)),
                    IngestedAtUtc = DateTime.UtcNow
                };
            }
        }

        await _vectorStore.UpsertAsync(points, cancellationToken);

        foreach (var document in documents.Values)
        {
            var existing = await _dbContext.KnowledgeDocuments
                .SingleOrDefaultAsync(x => x.SourcePath == document.SourcePath, cancellationToken);

            if (existing is null)
            {
                _dbContext.KnowledgeDocuments.Add(document);
                continue;
            }

            existing.Title = document.Title;
            existing.TagsCsv = document.TagsCsv;
            existing.ContentHash = document.ContentHash;
            existing.IngestedAtUtc = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Ingested {ChunkCount} knowledge chunks from {Path}.", chunks.Count, directoryPath);
        return chunks.Count;
    }

    private static string ComputeHash(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
