using RagSystem.Domain.Enums;

namespace RagSystem.Domain.Entities;

public class Repository
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? LocalPath { get; set; }
    public IndexingStatus Status { get; set; } = IndexingStatus.Pending;
    public string? ErrorMessage { get; set; }
    public int TotalChunks { get; set; }
    public DateTime? IndexedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CodeChunk> Chunks { get; set; } = new List<CodeChunk>();
}
