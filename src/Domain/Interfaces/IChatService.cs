namespace RagSystem.Domain.Interfaces;

public interface IChatService
{
    Task<string> CompleteChatAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken ct = default);
}
