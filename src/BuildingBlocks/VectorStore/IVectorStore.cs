namespace HotelGuestAgenticSupportPlatform.VectorStore;

public sealed record VectorPoint(
    string Id,
    IReadOnlyList<float> Vector,
    Dictionary<string, object?> Payload);

public sealed record VectorSearchResult(
    string Id,
    double Score,
    IReadOnlyDictionary<string, object?> Payload);

public interface IVectorStore
{
    Task EnsureCollectionAsync(int vectorSize, CancellationToken cancellationToken = default);
    Task UpsertAsync(IReadOnlyCollection<VectorPoint> points, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        IReadOnlyList<float> vector,
        int limit,
        CancellationToken cancellationToken = default);
}
