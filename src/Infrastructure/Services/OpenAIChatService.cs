using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagSystem.Domain.Interfaces;
using RagSystem.Infrastructure.Options;

namespace RagSystem.Infrastructure.Services;

public class OpenAIChatService : IChatService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAIOptions _options;
    private readonly ILogger<OpenAIChatService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public OpenAIChatService(
        HttpClient httpClient,
        IOptions<OpenAIOptions> options,
        ILogger<OpenAIChatService> logger)
    {
        _httpClient = httpClient;
        _options    = options.Value;
        _logger     = logger;
    }

    public async Task<string> CompleteChatAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken ct = default)
    {
        var requestBody = new
        {
            model    = _options.ChatModel,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userMessage  }
            },
            max_tokens  = _options.MaxTokens,
            temperature = _options.Temperature
        };

        _logger.LogDebug("Calling chat model: {Model}", _options.ChatModel);

        var response = await _httpClient.PostAsJsonAsync("/v1/chat/completions", requestBody, ct);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Chat API returned {(int)response.StatusCode}: {error}");
        }

        var body   = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<ChatCompletionResponse>(body, JsonOptions)
                     ?? throw new InvalidOperationException("Empty response from chat API.");

        return result.Choices.FirstOrDefault()?.Message?.Content
               ?? throw new InvalidOperationException("No content in chat response.");
    }

    // ─── Internal response models ──────────────────────────────────────────────

    private sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice> Choices { get; set; } = [];
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; set; }
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}
