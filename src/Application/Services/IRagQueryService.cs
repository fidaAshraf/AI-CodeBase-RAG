using RagSystem.Application.DTOs;

namespace RagSystem.Application.Services;

public interface IRagQueryService
{
    Task<QueryResponse> QueryAsync(QueryRequest request, CancellationToken ct = default);
}
