using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.VectorStore;
using Microsoft.Extensions.Logging;

namespace HotelGuestAgenticSupportPlatform.RAG;

public sealed class RagPipeline(
    MarkdownKnowledgeParser parser,
    ILlmClient llmClient,
    IVectorStore vectorStore,
    ILogger<RagPipeline> logger,
    Microsoft.Extensions.Options.IOptions<VectorStoreOptions> vectorOptions) : IRagPipeline
{
    private readonly MarkdownKnowledgeParser _parser = parser;
    private readonly ILlmClient _llmClient = llmClient;
    private readonly IVectorStore _vectorStore = vectorStore;
    private readonly ILogger<RagPipeline> _logger = logger;
    private readonly VectorStoreOptions _vectorOptions = vectorOptions.Value;

    public Task<IReadOnlyList<KnowledgeChunkRecord>> ChunkDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default)
        => Task.FromResult(_parser.ParseDirectory(directoryPath));

    public async Task<IReadOnlyList<KnowledgeSnippet>> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        await _vectorStore.EnsureCollectionAsync(_vectorOptions.EmbeddingDimensions, cancellationToken);

        var embedding = await _llmClient.CreateEmbeddingAsync(query, cancellationToken);
        var matches = await _vectorStore.SearchAsync(embedding, limit, cancellationToken);

        var results = matches
            .Select(match => new KnowledgeSnippet(
                match.Id,
                match.Payload.TryGetValue("title", out var title) ? Convert.ToString(title) ?? "Knowledge" : "Knowledge",
                match.Payload.TryGetValue("sourcePath", out var sourcePath) ? Convert.ToString(sourcePath) ?? string.Empty : string.Empty,
                match.Payload.TryGetValue("text", out var text) ? Convert.ToString(text) ?? string.Empty : string.Empty,
                match.Score,
                match.Payload.TryGetValue("tags", out var tagsRaw)
                    ? ParseTags(tagsRaw)
                    : []))
            .ToArray();

        _logger.LogInformation("Retrieved {Count} knowledge snippets for query.", results.Length);
        return results;
    }

    private static IReadOnlyList<string> ParseTags(object? value)
    {
        if (value is null)
        {
            return [];
        }

        if (value is string stringValue)
        {
            return stringValue
                .Trim('[', ']')
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        return [];
    }
}
