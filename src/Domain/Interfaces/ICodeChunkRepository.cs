using RagSystem.Domain.Entities;

namespace RagSystem.Domain.Interfaces;

public interface ICodeChunkRepository
{
    Task<IEnumerable<CodeChunk>> GetByRepositoryIdAsync(Guid repositoryId, CancellationToken ct = default);
    Task<IEnumerable<string>> GetDistinctFilePathsAsync(Guid repositoryId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<CodeChunk> chunks, CancellationToken ct = default);
    Task DeleteByRepositoryIdAsync(Guid repositoryId, CancellationToken ct = default);
}
