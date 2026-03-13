using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagSystem.Domain.Interfaces;
using RagSystem.Infrastructure.Options;

namespace RagSystem.Infrastructure.Services;

public class OpenAIEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAIOptions _options;
    private readonly ILogger<OpenAIEmbeddingService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public OpenAIEmbeddingService(
        HttpClient httpClient,
        IOptions<OpenAIOptions> options,
        ILogger<OpenAIEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _options    = options.Value;
        _logger     = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var results = await GenerateEmbeddingsAsync([text], ct);
        return results[0];
    }

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IEnumerable<string> texts,
        CancellationToken ct = default)
    {
        var textList = texts.ToList();

        var requestBody = new
        {
            input = textList,
            model = _options.EmbeddingModel
        };

        _logger.LogDebug("Requesting {Count} embeddings from {Model}", textList.Count, _options.EmbeddingModel);

        var response = await _httpClient.PostAsJsonAsync("/v1/embeddings", requestBody, ct);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Embedding API returned {(int)response.StatusCode}: {error}");
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<OpenAIEmbeddingResponse>(body, JsonOptions)
                     ?? throw new InvalidOperationException("Empty response from embedding API.");

        return result.Data
                     .OrderBy(d => d.Index)
                     .Select(d => d.Embedding)
                     .ToList();
    }

    // ─── Internal response models ──────────────────────────────────────────────

    private sealed class OpenAIEmbeddingResponse
    {
        [JsonPropertyName("data")]
        public List<EmbeddingData> Data { get; set; } = [];
    }

    private sealed class EmbeddingData
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("embedding")]
        public float[] Embedding { get; set; } = [];
    }
}
