using System.Text;
using System.Text.Json;
using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.VectorStore;

public sealed class QdrantVectorStore(
    HttpClient httpClient,
    IOptions<VectorStoreOptions> options) : IVectorStore
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly VectorStoreOptions _options = options.Value;

    public async Task EnsureCollectionAsync(int vectorSize, CancellationToken cancellationToken = default)
    {
        var request = new
        {
            vectors = new
            {
                size = vectorSize,
                distance = "Cosine"
            }
        };

        using var content = CreateJson(request);
        using var response = await _httpClient.PutAsync(
            $"/collections/{_options.CollectionName}",
            content,
            cancellationToken);

        if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            return;
        }

        response.EnsureSuccessStatusCode();
    }

    public async Task UpsertAsync(IReadOnlyCollection<VectorPoint> points, CancellationToken cancellationToken = default)
    {
        if (points.Count == 0)
        {
            return;
        }

        var request = new
        {
            points = points.Select(point => new
            {
                id = point.Id,
                vector = point.Vector,
                payload = point.Payload
            })
        };

        using var content = CreateJson(request);
        using var response = await _httpClient.PutAsync(
            $"/collections/{_options.CollectionName}/points",
            content,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        IReadOnlyList<float> vector,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var request = new
        {
            vector,
            limit,
            with_payload = true
        };

        using var content = CreateJson(request);
        using var response = await _httpClient.PostAsync(
            $"/collections/{_options.CollectionName}/points/search",
            content,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var results = new List<VectorSearchResult>();

        foreach (var item in document.RootElement.GetProperty("result").EnumerateArray())
        {
            var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            foreach (var property in item.GetProperty("payload").EnumerateObject())
            {
                payload[property.Name] = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.TryGetInt64(out var longValue)
                        ? longValue
                        : property.Value.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => property.Value.GetRawText()
                };
            }

            results.Add(
                new VectorSearchResult(
                    item.GetProperty("id").ToString(),
                    item.GetProperty("score").GetDouble(),
                    payload));
        }

        return results;
    }

    private static StringContent CreateJson(object value)
        => new(
            JsonSerializer.Serialize(value, JsonDefaults.Options),
            Encoding.UTF8,
            "application/json");
}
