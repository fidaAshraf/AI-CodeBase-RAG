namespace RagSystem.Domain.Entities;

public class CodeChunk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RepositoryId { get; set; }
    public Repository Repository { get; set; } = null!;

    public string FilePath { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public int TokenCount { get; set; }

    /// <summary>JSON-serialized float[] embedding vector produced by the embedding model.</summary>
    public string? EmbeddingJson { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
