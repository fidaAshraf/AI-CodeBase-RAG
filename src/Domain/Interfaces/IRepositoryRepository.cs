using RagSystem.Domain.Entities;

namespace RagSystem.Domain.Interfaces;

public interface IRepositoryRepository
{
    Task<Repository?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Repository?> GetByUrlAsync(string url, CancellationToken ct = default);
    Task<IEnumerable<Repository>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(Repository repository, CancellationToken ct = default);
    Task UpdateAsync(Repository repository, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
