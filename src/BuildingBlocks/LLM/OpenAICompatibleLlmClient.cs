using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.LLM;

public sealed class OpenAICompatibleLlmClient(
    HttpClient httpClient,
    IOptions<LlmOptions> options,
    ILogger<OpenAICompatibleLlmClient> logger) : ILlmClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly LlmOptions _options = options.Value;
    private readonly ILogger<OpenAICompatibleLlmClient> _logger = logger;

    public async Task<string> CompleteAsync(
        string systemPrompt,
        string userPrompt,
        bool expectJson,
        CancellationToken cancellationToken = default)
    {
        if (_options.Provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
        {
            return await CompleteWithOllamaAsync(systemPrompt, userPrompt, expectJson, cancellationToken);
        }

        return await CompleteWithOpenAiCompatibleAsync(systemPrompt, userPrompt, expectJson, cancellationToken);
    }

    public async Task<IReadOnlyList<float>> CreateEmbeddingAsync(string input, CancellationToken cancellationToken = default)
    {
        if (_options.Provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
        {
            return await CreateOllamaEmbeddingAsync(input, cancellationToken);
        }

        var request = new
        {
            model = _options.EmbeddingModel,
            input
        };

        using var httpRequest = CreateRequest(HttpMethod.Post, "/v1/embeddings", request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var values = document.RootElement
            .GetProperty("data")[0]
            .GetProperty("embedding")
            .EnumerateArray()
            .Select(x => x.GetSingle())
            .ToArray();

        return values;
    }

    private async Task<string> CompleteWithOllamaAsync(
        string systemPrompt,
        string userPrompt,
        bool expectJson,
        CancellationToken cancellationToken)
    {
        var request = new
        {
            model = _options.ChatModel,
            stream = false,
            format = expectJson ? "json" : null,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var httpRequest = CreateRequest(HttpMethod.Post, "/api/chat", request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var content = document.RootElement.GetProperty("message").GetProperty("content").GetString();
        return content ?? string.Empty;
    }

    private async Task<string> CompleteWithOpenAiCompatibleAsync(
        string systemPrompt,
        string userPrompt,
        bool expectJson,
        CancellationToken cancellationToken)
    {
        var request = new
        {
            model = _options.ChatModel,
            temperature = _options.Temperature,
            response_format = expectJson ? new { type = "json_object" } : null,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var httpRequest = CreateRequest(HttpMethod.Post, "/v1/chat/completions", request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return content ?? string.Empty;
    }

    private async Task<IReadOnlyList<float>> CreateOllamaEmbeddingAsync(string input, CancellationToken cancellationToken)
    {
        var request = new
        {
            model = _options.EmbeddingModel,
            input
        };

        foreach (var route in new[] { "/api/embed", "/api/embeddings" })
        {
            try
            {
                using var httpRequest = CreateRequest(HttpMethod.Post, route, request);
                using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
                response.EnsureSuccessStatusCode();

                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;

                if (root.TryGetProperty("embeddings", out var embeddingsNode))
                {
                    var first = embeddingsNode.ValueKind == JsonValueKind.Array && embeddingsNode[0].ValueKind == JsonValueKind.Array
                        ? embeddingsNode[0]
                        : embeddingsNode;

                    return first.EnumerateArray().Select(x => x.GetSingle()).ToArray();
                }

                if (root.TryGetProperty("embedding", out var embeddingNode))
                {
                    return embeddingNode.EnumerateArray().Select(x => x.GetSingle()).ToArray();
                }
            }
            catch (Exception exception) when (route == "/api/embed")
            {
                _logger.LogDebug(exception, "Falling back from Ollama route {Route}.", route);
            }
        }

        throw new InvalidOperationException("Unable to generate embedding with Ollama.");
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string route, object payload)
    {
        var request = new HttpRequestMessage(method, route)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload, JsonDefaults.Options),
                Encoding.UTF8,
                "application/json")
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        return request;
    }
}
