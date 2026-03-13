using Microsoft.AspNetCore.Mvc;
using RagSystem.Application.Services;
using RagSystem.Domain.Interfaces;

namespace RagSystem.Api.Controllers;

[ApiController]
[Route("api/files")]
[Produces("application/json")]
public class FilesController : ControllerBase
{
    private readonly ICodeChunkRepository _chunkRepo;
    private readonly IDocumentationService _documentationService;

    public FilesController(
        ICodeChunkRepository chunkRepo,
        IDocumentationService documentationService)
    {
        _chunkRepo            = chunkRepo;
        _documentationService = documentationService;
    }

    /// <summary>List all distinct file paths indexed for a repository.</summary>
    [HttpGet("{repositoryId:guid}")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFiles(Guid repositoryId, CancellationToken ct)
    {
        var files = await _chunkRepo.GetDistinctFilePathsAsync(repositoryId, ct);
        return Ok(files);
    }

    /// <summary>
    /// Generate an LLM-powered Markdown documentation summary for a specific file.
    /// </summary>
    [HttpGet("{repositoryId:guid}/docs")]
    [ProducesResponseType(typeof(FileDocResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDocumentation(
        Guid   repositoryId,
        [FromQuery] string filePath,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return BadRequest(new ErrorResponse("filePath query parameter is required."));

        var docs = await _documentationService.GenerateFileDocumentationAsync(
            repositoryId, filePath, ct);

        return Ok(new FileDocResponse(filePath, docs));
    }
}

public record FileDocResponse(string FilePath, string Documentation);
