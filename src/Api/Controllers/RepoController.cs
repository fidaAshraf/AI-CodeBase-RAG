using Microsoft.AspNetCore.Mvc;
using RagSystem.Application.DTOs;
using RagSystem.Application.Services;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Api.Controllers;

[ApiController]
[Route("api/repo")]
[Produces("application/json")]
public class RepoController : ControllerBase
{
    private readonly IRepositoryIngestionService _ingestionService;
    private readonly IRepositoryRepository _repositoryRepo;
    private readonly ICodeChunkRepository _chunkRepo;

    public RepoController(
        IRepositoryIngestionService ingestionService,
        IRepositoryRepository repositoryRepo,
        ICodeChunkRepository chunkRepo)
    {
        _ingestionService = ingestionService;
        _repositoryRepo   = repositoryRepo;
        _chunkRepo        = chunkRepo;
    }

    /// <summary>
    /// Index (or re-index) a GitHub repository.
    /// Clones the repo, chunks the code, generates embeddings, and stores them for querying.
    /// </summary>
    [HttpPost("index")]
    [ProducesResponseType(typeof(IndexRepoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> IndexRepository(
        [FromBody] IndexRepoRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RepoUrl))
            return BadRequest(new ErrorResponse("Repository URL is required."));

        var result = await _ingestionService.IndexRepositoryAsync(
            new IndexRepositoryRequest(request.RepoUrl, request.Branch), ct);

        if (!result.Success)
            return StatusCode(StatusCodes.Status500InternalServerError,
                              new ErrorResponse(result.ErrorMessage ?? "Indexing failed."));

        return Ok(new IndexRepoResponse(
            result.RepositoryId,
            result.ChunksIndexed,
            $"Repository indexed successfully with {result.ChunksIndexed} chunks."));
    }

    /// <summary>List all indexed repositories.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<RepositoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRepositories(CancellationToken ct)
    {
        var repos = await _repositoryRepo.GetAllAsync(ct);
        var dtos  = repos.Select(r => new RepositoryDto(
            r.Id, r.Url, r.Name, r.Status.ToString(),
            r.TotalChunks, r.IndexedAt, r.CreatedAt, r.ErrorMessage));
        return Ok(dtos);
    }

    /// <summary>Get details of a specific repository.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RepositoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRepository(Guid id, CancellationToken ct)
    {
        var repo = await _repositoryRepo.GetByIdAsync(id, ct);
        if (repo is null) return NotFound();

        var dto = new RepositoryDto(
            repo.Id, repo.Url, repo.Name, repo.Status.ToString(),
            repo.TotalChunks, repo.IndexedAt, repo.CreatedAt, repo.ErrorMessage);

        return Ok(dto);
    }

    /// <summary>Delete a repository and all its indexed data.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRepository(Guid id, CancellationToken ct)
    {
        var repo = await _repositoryRepo.GetByIdAsync(id, ct);
        if (repo is null) return NotFound();

        await _repositoryRepo.DeleteAsync(id, ct);
        return NoContent();
    }
}

// ─── Request / Response models ─────────────────────────────────────────────────

public record IndexRepoRequest(string RepoUrl, string? Branch = null);

public record IndexRepoResponse(Guid RepositoryId, int ChunksIndexed, string Message);

public record ErrorResponse(string Error);
