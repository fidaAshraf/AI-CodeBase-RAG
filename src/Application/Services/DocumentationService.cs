using Microsoft.Extensions.Logging;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Application.Services;

public class DocumentationService : IDocumentationService
{
    private readonly ICodeChunkRepository _chunkRepo;
    private readonly IChatService _chatService;
    private readonly ILogger<DocumentationService> _logger;

    public DocumentationService(
        ICodeChunkRepository chunkRepo,
        IChatService chatService,
        ILogger<DocumentationService> logger)
    {
        _chunkRepo    = chunkRepo;
        _chatService  = chatService;
        _logger       = logger;
    }

    public async Task<string> GenerateFileDocumentationAsync(
        Guid repositoryId,
        string filePath,
        CancellationToken ct = default)
    {
        var chunks = (await _chunkRepo.GetByRepositoryIdAsync(repositoryId, ct))
            .Where(c => c.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.StartLine)
            .ToList();

        if (chunks.Count == 0)
            return $"> File `{filePath}` was not found in the repository index.";

        // Concatenate chunks; cap at ~8 000 chars to stay within context limits
        var fullContent = string.Join("\n\n", chunks.Select(c => c.Content));
        var truncated   = fullContent.Length > 8_000
            ? fullContent[..8_000] + "\n… (truncated)"
            : fullContent;

        _logger.LogInformation("Generating docs for {FilePath} in repo {RepoId}", filePath, repositoryId);

        const string systemPrompt =
            "You are a senior technical writer specialising in software documentation. " +
            "Generate comprehensive Markdown documentation for the provided source file. " +
            "Include: file purpose, classes/functions/exports, parameters, return values, " +
            "notable patterns, and brief usage examples where applicable. " +
            "Use clean Markdown with headers, code blocks, and tables where useful.";

        var userMessage =
            $"Generate documentation for the file `{filePath}`.\n\n" +
            $"```\n{truncated}\n```";

        return await _chatService.CompleteChatAsync(systemPrompt, userMessage, ct);
    }
}
