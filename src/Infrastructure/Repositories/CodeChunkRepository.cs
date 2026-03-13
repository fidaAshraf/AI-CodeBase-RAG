using Microsoft.EntityFrameworkCore;
using RagSystem.Domain.Entities;
using RagSystem.Domain.Interfaces;
using RagSystem.Infrastructure.Data;

namespace RagSystem.Infrastructure.Repositories;

public class CodeChunkRepository : ICodeChunkRepository
{
    private readonly AppDbContext _context;

    public CodeChunkRepository(AppDbContext context) => _context = context;

    public async Task<IEnumerable<CodeChunk>> GetByRepositoryIdAsync(
        Guid repositoryId,
        CancellationToken ct = default)
        => await _context.CodeChunks
                         .AsNoTracking()
                         .Where(c => c.RepositoryId == repositoryId)
                         .ToListAsync(ct);

    public async Task<IEnumerable<string>> GetDistinctFilePathsAsync(
        Guid repositoryId,
        CancellationToken ct = default)
        => await _context.CodeChunks
                         .AsNoTracking()
                         .Where(c => c.RepositoryId == repositoryId)
                         .Select(c => c.FilePath)
                         .Distinct()
                         .OrderBy(f => f)
                         .ToListAsync(ct);

    public async Task AddRangeAsync(IEnumerable<CodeChunk> chunks, CancellationToken ct = default)
    {
        await _context.CodeChunks.AddRangeAsync(chunks, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteByRepositoryIdAsync(Guid repositoryId, CancellationToken ct = default)
    {
        // Use ExecuteDeleteAsync for a single round-trip (EF Core 7+)
        await _context.CodeChunks
                      .Where(c => c.RepositoryId == repositoryId)
                      .ExecuteDeleteAsync(ct);
    }
}
