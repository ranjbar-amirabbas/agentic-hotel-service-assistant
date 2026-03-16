using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.RAG;

public sealed record KnowledgeChunkRecord(
    string Id,
    string SourcePath,
    string Title,
    IReadOnlyList<string> Tags,
    string Text);

public interface IRagPipeline
{
    Task<IReadOnlyList<KnowledgeChunkRecord>> ChunkDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeSnippet>> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default);
}
