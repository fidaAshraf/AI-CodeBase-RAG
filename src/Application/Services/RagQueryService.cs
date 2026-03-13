using System.Text;
using Microsoft.Extensions.Logging;
using RagSystem.Application.DTOs;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Application.Services;

public class RagQueryService : IRagQueryService
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly IChatService _chatService;
    private readonly IRepositoryRepository _repositoryRepo;
    private readonly ILogger<RagQueryService> _logger;

    public RagQueryService(
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        IChatService chatService,
        IRepositoryRepository repositoryRepo,
        ILogger<RagQueryService> logger)
    {
        _embeddingService = embeddingService;
        _vectorStore      = vectorStore;
        _chatService      = chatService;
        _repositoryRepo   = repositoryRepo;
        _logger           = logger;
    }

    public async Task<QueryResponse> QueryAsync(QueryRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Processing query for repository {RepoId}: {Question}",
            request.RepositoryId, request.Question);

        var repo = await _repositoryRepo.GetByIdAsync(request.RepositoryId, ct);
        if (repo is null)
            return new QueryResponse(
                "Repository not found. Please index a repository first.",
                [],
                request.RepositoryId);

        // ── 1. Embed the question ─────────────────────────────────────────────
        var questionEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Question, ct);

        // ── 2. Retrieve the most relevant chunks ──────────────────────────────
        var searchResults = await _vectorStore.SearchAsync(
            questionEmbedding,
            request.RepositoryId,
            request.TopK,
            ct);

        if (searchResults.Count == 0)
            return new QueryResponse(
                "No relevant code found for your question. " +
                "Ensure the repository has been indexed and try rephrasing.",
                [],
                request.RepositoryId);

        // ── 3. Build context for the LLM ──────────────────────────────────────
        var context = BuildContext(searchResults);

        const string systemPrompt =
            "You are an expert code assistant analyzing a software codebase. " +
            "Answer the developer's question using the provided code excerpts as context. " +
            "Reference specific file paths and line numbers when helpful. " +
            "If the answer cannot be found in the provided context, say so clearly. " +
            "Format code examples in Markdown code blocks.";

        var userMessage =
            $"## Code Context\n\n{context}\n\n" +
            $"## Question\n\n{request.Question}";

        // ── 4. Call the LLM ────────────────────────────────────────────────────
        var answer = await _chatService.CompleteChatAsync(systemPrompt, userMessage, ct);

        // ── 5. Build response ──────────────────────────────────────────────────
        var sources = searchResults
            .Select(r => new SourceReference(
                r.FilePath,
                r.Content.Length > 600 ? r.Content[..600] + "…" : r.Content,
                r.Language,
                r.StartLine,
                r.EndLine,
                r.Score))
            .ToList();

        return new QueryResponse(answer, sources, request.RepositoryId);
    }

    private static string BuildContext(IReadOnlyList<Domain.Interfaces.VectorSearchResult> results)
    {
        var sb = new StringBuilder();
        var idx = 1;

        foreach (var r in results)
        {
            sb.AppendLine($"### [{idx++}] `{r.FilePath}` — lines {r.StartLine}–{r.EndLine} (relevance: {r.Score:F3})");
            sb.AppendLine($"```{r.Language}");
            sb.AppendLine(r.Content);
            sb.AppendLine("```");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
