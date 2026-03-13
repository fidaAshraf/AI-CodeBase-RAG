using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Infrastructure.Services;

/// <summary>
/// In-memory vector index backed by the SQL Server chunk store.
/// Embeddings are loaded on first use per repository and cached indefinitely.
/// Call <see cref="RebuildIndexAsync"/> or <see cref="InvalidateCache"/> to refresh.
/// </summary>
public class InMemoryVectorStore : IVectorStore
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InMemoryVectorStore> _logger;

    // repositoryId → list of indexed vector entries
    private readonly ConcurrentDictionary<Guid, List<VectorEntry>> _cache = new();

    private sealed record VectorEntry(
        Guid   ChunkId,
        string FilePath,
        string Content,
        string Language,
        int    StartLine,
        int    EndLine,
        float[] Embedding);

    public InMemoryVectorStore(
        IServiceScopeFactory scopeFactory,
        ILogger<InMemoryVectorStore> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    public void InvalidateCache(Guid repositoryId)
    {
        _cache.TryRemove(repositoryId, out _);
        _logger.LogDebug("Vector index cache evicted for repository {RepoId}", repositoryId);
    }

    public async Task RebuildIndexAsync(Guid repositoryId, CancellationToken ct = default)
    {
        _cache.TryRemove(repositoryId, out _);
        await LoadIndexAsync(repositoryId, ct);
        _logger.LogInformation("Vector index rebuilt for repository {RepoId}", repositoryId);
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        Guid    repositoryId,
        int     topK = 5,
        CancellationToken ct = default)
    {
        if (!_cache.TryGetValue(repositoryId, out var entries))
            entries = await LoadIndexAsync(repositoryId, ct);

        if (entries.Count == 0)
            return [];

        return entries
            .Select(e => new VectorSearchResult(
                e.ChunkId,
                e.FilePath,
                e.Content,
                e.Language,
                e.StartLine,
                e.EndLine,
                CosineSimilarity(queryEmbedding, e.Embedding)))
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();
    }

    // ─── Private helpers ───────────────────────────────────────────────────────

    private async Task<List<VectorEntry>> LoadIndexAsync(Guid repositoryId, CancellationToken ct)
    {
        _logger.LogDebug("Loading vector index for repository {RepoId}", repositoryId);

        // Create a scope so we can resolve the scoped ICodeChunkRepository from this singleton
        using var scope     = _scopeFactory.CreateScope();
        var chunkRepo       = scope.ServiceProvider.GetRequiredService<ICodeChunkRepository>();
        var chunks          = await chunkRepo.GetByRepositoryIdAsync(repositoryId, ct);

        var entries = chunks
            .Where(c => !string.IsNullOrEmpty(c.EmbeddingJson))
            .Select(c =>
            {
                var embedding = JsonSerializer.Deserialize<float[]>(c.EmbeddingJson!)!;
                return new VectorEntry(
                    c.Id, c.FilePath, c.Content, c.Language,
                    c.StartLine, c.EndLine, embedding);
            })
            .ToList();

        _cache[repositoryId] = entries;

        _logger.LogDebug("Loaded {Count} vectors for repository {RepoId}", entries.Count, repositoryId);
        return entries;
    }

    /// <summary>Cosine similarity between two equal-length float vectors.</summary>
    private static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0f;

        float dot   = 0f;
        float normA = 0f;
        float normB = 0f;

        for (var i = 0; i < a.Length; i++)
        {
            dot   += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        var denom = MathF.Sqrt(normA) * MathF.Sqrt(normB);
        return denom < 1e-10f ? 0f : dot / denom;
    }
}
