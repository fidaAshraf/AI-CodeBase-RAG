using System.Collections.Concurrent;
using RagSystem.Domain.Entities;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Infrastructure.Repositories;

// ─────────────────────────────────────────────────────────────────────────────
// Shared singleton data store — all data lives in memory for this demo.
// Both repository implementations below share the same instance via DI.
// ─────────────────────────────────────────────────────────────────────────────

public sealed class InMemoryDataStore
{
    public ConcurrentDictionary<Guid, Repository> Repositories { get; } = new();
    public ConcurrentBag<CodeChunk>               CodeChunks   { get; } = new();
}

// ─── IRepositoryRepository ────────────────────────────────────────────────────

public class InMemoryRepositoryRepository : IRepositoryRepository
{
    private readonly InMemoryDataStore _store;
    public InMemoryRepositoryRepository(InMemoryDataStore store) => _store = store;

    public Task<Repository?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_store.Repositories.TryGetValue(id, out var r) ? r : null);

    public Task<Repository?> GetByUrlAsync(string url, CancellationToken ct = default)
        => Task.FromResult(
            _store.Repositories.Values.FirstOrDefault(r =>
                r.Url.Equals(url, StringComparison.OrdinalIgnoreCase)));

    public Task<IEnumerable<Repository>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult(
            _store.Repositories.Values.OrderByDescending(r => r.CreatedAt).AsEnumerable());

    public Task AddAsync(Repository repository, CancellationToken ct = default)
    {
        _store.Repositories[repository.Id] = repository;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Repository repository, CancellationToken ct = default)
    {
        _store.Repositories[repository.Id] = repository;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _store.Repositories.TryRemove(id, out _);

        // Also remove associated chunks
        var toRemove = _store.CodeChunks.Where(c => c.RepositoryId == id).ToList();
        // ConcurrentBag doesn't support removal; rebuild it
        var remaining = _store.CodeChunks.Where(c => c.RepositoryId != id).ToList();
        while (_store.CodeChunks.TryTake(out _)) { }
        foreach (var chunk in remaining)
            _store.CodeChunks.Add(chunk);

        return Task.CompletedTask;
    }
}

// ─── ICodeChunkRepository ─────────────────────────────────────────────────────

public class InMemoryCodeChunkRepository : ICodeChunkRepository
{
    private readonly InMemoryDataStore _store;
    public InMemoryCodeChunkRepository(InMemoryDataStore store) => _store = store;

    public Task<IEnumerable<CodeChunk>> GetByRepositoryIdAsync(
        Guid repositoryId, CancellationToken ct = default)
        => Task.FromResult(
            _store.CodeChunks.Where(c => c.RepositoryId == repositoryId).AsEnumerable());

    public Task<IEnumerable<string>> GetDistinctFilePathsAsync(
        Guid repositoryId, CancellationToken ct = default)
        => Task.FromResult(
            _store.CodeChunks
                  .Where(c => c.RepositoryId == repositoryId)
                  .Select(c => c.FilePath)
                  .Distinct()
                  .OrderBy(f => f)
                  .AsEnumerable());

    public Task AddRangeAsync(IEnumerable<CodeChunk> chunks, CancellationToken ct = default)
    {
        foreach (var chunk in chunks)
            _store.CodeChunks.Add(chunk);
        return Task.CompletedTask;
    }

    public Task DeleteByRepositoryIdAsync(Guid repositoryId, CancellationToken ct = default)
    {
        // Rebuild bag without chunks for this repo
        var remaining = _store.CodeChunks.Where(c => c.RepositoryId != repositoryId).ToList();
        while (_store.CodeChunks.TryTake(out _)) { }
        foreach (var chunk in remaining)
            _store.CodeChunks.Add(chunk);
        return Task.CompletedTask;
    }
}
