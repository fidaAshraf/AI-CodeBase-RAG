namespace RagSystem.Infrastructure.Options;

public class OpenAIOptions
{
    public const string SectionName = "OpenAI";

    /// <summary>API key for OpenAI or OpenAI-compatible service (e.g. Azure OpenAI, Ollama).</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Base URL of the API (default: https://api.openai.com). No trailing slash.</summary>
    public string BaseUrl { get; set; } = "https://api.openai.com";

    /// <summary>Embedding model identifier (e.g. text-embedding-3-small).</summary>
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";

    /// <summary>Chat completion model identifier (e.g. gpt-4o-mini).</summary>
    public string ChatModel { get; set; } = "gpt-4o-mini";

    /// <summary>Max tokens allowed in the chat completion response.</summary>
    public int MaxTokens { get; set; } = 2048;

    /// <summary>Temperature for chat completions (0 = deterministic, 1 = creative).</summary>
    public double Temperature { get; set; } = 0.2;
}
