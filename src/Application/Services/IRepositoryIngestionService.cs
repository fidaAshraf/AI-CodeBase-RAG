using RagSystem.Application.DTOs;

namespace RagSystem.Application.Services;

public interface IRepositoryIngestionService
{
    Task<IndexRepositoryResult> IndexRepositoryAsync(
        IndexRepositoryRequest request,
        CancellationToken ct = default);
}
