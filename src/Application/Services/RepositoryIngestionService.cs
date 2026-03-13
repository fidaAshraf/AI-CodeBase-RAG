using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagSystem.Application.DTOs;
using RagSystem.Application.Options;
using RagSystem.Domain.Entities;
using RagSystem.Domain.Enums;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Application.Services;

public class RepositoryIngestionService : IRepositoryIngestionService
{
    private readonly IGitService _gitService;
    private readonly ICodeChunkingService _chunkingService;
    private readonly IEmbeddingService _embeddingService;
    private readonly IRepositoryRepository _repositoryRepo;
    private readonly ICodeChunkRepository _chunkRepo;
    private readonly IVectorStore _vectorStore;
    private readonly IngestionOptions _options;
    private readonly ILogger<RepositoryIngestionService> _logger;

    public RepositoryIngestionService(
        IGitService gitService,
        ICodeChunkingService chunkingService,
        IEmbeddingService embeddingService,
        IRepositoryRepository repositoryRepo,
        ICodeChunkRepository chunkRepo,
        IVectorStore vectorStore,
        IOptions<IngestionOptions> options,
        ILogger<RepositoryIngestionService> logger)
    {
        _gitService      = gitService;
        _chunkingService = chunkingService;
        _embeddingService = embeddingService;
        _repositoryRepo  = repositoryRepo;
        _chunkRepo       = chunkRepo;
        _vectorStore     = vectorStore;
        _options         = options.Value;
        _logger          = logger;
    }

    public async Task<IndexRepositoryResult> IndexRepositoryAsync(
        IndexRepositoryRequest request,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Starting ingestion for repository: {Url}", request.RepoUrl);

        // Upsert repository record
        var repo = await _repositoryRepo.GetByUrlAsync(request.RepoUrl, ct);
        if (repo is null)
        {
            repo = new Repository
            {
                Url  = request.RepoUrl,
                Name = ExtractRepoName(request.RepoUrl)
            };
            await _repositoryRepo.AddAsync(repo, ct);
        }
        else
        {
            // Remove existing chunks so we get a fresh index
            await _chunkRepo.DeleteByRepositoryIdAsync(repo.Id, ct);
            _vectorStore.InvalidateCache(repo.Id);
        }

        repo.Status       = IndexingStatus.Processing;
        repo.ErrorMessage = null;
        await _repositoryRepo.UpdateAsync(repo, ct);

        string? localPath = null;

        try
        {
            // ── Step 1: clone ────────────────────────────────────────────────
            _logger.LogInformation("Cloning repository...");
            localPath = await _gitService.CloneRepositoryAsync(request.RepoUrl, request.Branch, ct);

            // ── Step 2: enumerate files ───────────────────────────────────────
            var files = _gitService
                .GetRepositoryFiles(localPath, _options.SupportedExtensions, _options.ExcludedDirectories)
                .ToList();

            _logger.LogInformation("Found {FileCount} files to process", files.Count);

            // ── Step 3: chunk files ───────────────────────────────────────────
            var allChunks = new List<CodeChunk>();

            foreach (var absolutePath in files)
            {
                ct.ThrowIfCancellationRequested();

                var relativePath = Path.GetRelativePath(localPath, absolutePath)
                                       .Replace('\\', '/');

                string content;
                try
                {
                    var fileInfo = new FileInfo(absolutePath);
                    if (fileInfo.Length > _options.MaxFileSizeBytes)
                    {
                        _logger.LogDebug("Skipping oversized file: {Path}", relativePath);
                        continue;
                    }
                    content = await File.ReadAllTextAsync(absolutePath, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read file: {Path}", relativePath);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(content)) continue;

                foreach (var chunk in _chunkingService.ChunkFile(relativePath, content))
                {
                    allChunks.Add(new CodeChunk
                    {
                        RepositoryId = repo.Id,
                        FilePath     = chunk.FilePath,
                        Language     = chunk.Language,
                        Content      = chunk.Content,
                        StartLine    = chunk.StartLine,
                        EndLine      = chunk.EndLine,
                        TokenCount   = chunk.TokenCount
                    });
                }
            }

            _logger.LogInformation("Created {ChunkCount} chunks; generating embeddings...", allChunks.Count);

            // ── Step 4: generate embeddings in batches ────────────────────────
            for (var i = 0; i < allChunks.Count; i += _options.EmbeddingBatchSize)
            {
                ct.ThrowIfCancellationRequested();

                var batch     = allChunks.Skip(i).Take(_options.EmbeddingBatchSize).ToList();
                var texts     = batch.Select(c => c.Content);
                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts, ct);

                for (var j = 0; j < batch.Count; j++)
                    batch[j].EmbeddingJson = JsonSerializer.Serialize(embeddings[j]);

                _logger.LogInformation(
                    "Embedded {Done}/{Total} chunks",
                    Math.Min(i + _options.EmbeddingBatchSize, allChunks.Count),
                    allChunks.Count);
            }

            // ── Step 5: persist chunks ────────────────────────────────────────
            await _chunkRepo.AddRangeAsync(allChunks, ct);

            // ── Step 6: rebuild in-memory vector index ────────────────────────
            await _vectorStore.RebuildIndexAsync(repo.Id, ct);

            // ── Step 7: mark repository as indexed ────────────────────────────
            repo.Status      = IndexingStatus.Completed;
            repo.IndexedAt   = DateTime.UtcNow;
            repo.TotalChunks = allChunks.Count;
            await _repositoryRepo.UpdateAsync(repo, ct);

            _logger.LogInformation(
                "Repository {Name} indexed successfully with {Count} chunks",
                repo.Name, allChunks.Count);

            return new IndexRepositoryResult(repo.Id, true, null, allChunks.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ingestion failed for {Url}", request.RepoUrl);

            repo.Status       = IndexingStatus.Failed;
            repo.ErrorMessage = ex.Message;
            await _repositoryRepo.UpdateAsync(repo, ct);

            return new IndexRepositoryResult(repo.Id, false, ex.Message);
        }
        finally
        {
            // Always clean up the cloned repository from disk
            if (localPath is not null)
                _gitService.DeleteRepository(localPath);
        }
    }

    private static string ExtractRepoName(string url)
    {
        var trimmed = url.TrimEnd('/');
        var last    = trimmed.Split('/').LastOrDefault() ?? trimmed;
        return last.EndsWith(".git", StringComparison.OrdinalIgnoreCase)
            ? last[..^4]
            : last;
    }
}
