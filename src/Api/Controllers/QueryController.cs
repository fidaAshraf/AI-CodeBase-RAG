using Microsoft.AspNetCore.Mvc;
using RagSystem.Application.DTOs;
using RagSystem.Application.Services;

namespace RagSystem.Api.Controllers;

[ApiController]
[Route("api/query")]
[Produces("application/json")]
public class QueryController : ControllerBase
{
    private readonly IRagQueryService _ragQueryService;

    public QueryController(IRagQueryService ragQueryService)
    {
        _ragQueryService = ragQueryService;
    }

    /// <summary>
    /// Ask a natural-language question about an indexed repository.
    /// Returns an LLM-generated answer with relevant source references.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(QueryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Query(
        [FromBody] QueryApiRequest request,
        CancellationToken ct)
    {
        if (request.RepositoryId == Guid.Empty)
            return BadRequest(new ErrorResponse("A valid repositoryId is required."));

        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new ErrorResponse("Question cannot be empty."));

        var topK = Math.Clamp(request.TopK, 1, 20);

        var response = await _ragQueryService.QueryAsync(
            new QueryRequest(request.RepositoryId, request.Question, topK), ct);

        return Ok(response);
    }
}

public record QueryApiRequest(
    Guid   RepositoryId,
    string Question,
    int    TopK = 5);
