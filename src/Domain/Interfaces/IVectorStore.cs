namespace RagSystem.Domain.Interfaces;

/// <summary>Result item returned by a vector similarity search.</summary>
public record VectorSearchResult(
    Guid ChunkId,
    string FilePath,
    string Content,
    string Language,
    int StartLine,
    int EndLine,
    float Score);

public interface IVectorStore
{
    /// <summary>Find the top-K chunks most similar to the query embedding within a repository.</summary>
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        Guid repositoryId,
        int topK = 5,
        CancellationToken ct = default);

    /// <summary>Reload the in-memory index for a repository from the database.</summary>
    Task RebuildIndexAsync(Guid repositoryId, CancellationToken ct = default);

    /// <summary>Evict cached vectors for a repository (called before re-indexing).</summary>
    void InvalidateCache(Guid repositoryId);
}
