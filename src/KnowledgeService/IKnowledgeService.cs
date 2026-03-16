using HotelGuestAgenticSupportPlatform.Common;

namespace HotelGuestAgenticSupportPlatform.KnowledgeService;

public interface IKnowledgeService
{
    Task<IReadOnlyList<KnowledgeSnippet>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default);

    Task<int> IngestDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default);
}
