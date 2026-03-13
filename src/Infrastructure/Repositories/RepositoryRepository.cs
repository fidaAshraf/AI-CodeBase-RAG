using Microsoft.EntityFrameworkCore;
using RagSystem.Domain.Entities;
using RagSystem.Domain.Interfaces;
using RagSystem.Infrastructure.Data;

namespace RagSystem.Infrastructure.Repositories;

public class RepositoryRepository : IRepositoryRepository
{
    private readonly AppDbContext _context;

    public RepositoryRepository(AppDbContext context) => _context = context;

    public async Task<Repository?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Repositories
                         .AsNoTracking()
                         .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<Repository?> GetByUrlAsync(string url, CancellationToken ct = default)
        => await _context.Repositories
                         .AsNoTracking()
                         .FirstOrDefaultAsync(r => r.Url == url, ct);

    public async Task<IEnumerable<Repository>> GetAllAsync(CancellationToken ct = default)
        => await _context.Repositories
                         .AsNoTracking()
                         .OrderByDescending(r => r.CreatedAt)
                         .ToListAsync(ct);

    public async Task AddAsync(Repository repository, CancellationToken ct = default)
    {
        await _context.Repositories.AddAsync(repository, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Repository repository, CancellationToken ct = default)
    {
        _context.Repositories.Update(repository);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var repo = await _context.Repositories.FindAsync(new object[] { id }, ct);
        if (repo is not null)
        {
            _context.Repositories.Remove(repo);
            await _context.SaveChangesAsync(ct);
        }
    }
}
