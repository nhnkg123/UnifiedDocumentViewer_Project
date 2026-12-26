using Microsoft.AspNetCore.Mvc;
using UnifiedDocumentViewer.Application.SearchHistory;
using UnifiedDocumentViewer.Application.SearchHistory.Contracts;

namespace UnifiedDocumentViewer.Api.Controllers;

[ApiController]
[Route("api/search-history")]
public sealed class SearchHistoryController(ISearchHistoryService searchHistoryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SearchHistoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SearchHistoryResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var histories = await searchHistoryService.GetAllAsync(cancellationToken);
        return Ok(histories);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(SearchHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SearchHistoryResponse>> GetById(string id, CancellationToken cancellationToken)
    {
        if (!TryParseId(id, out var parsedId))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid search history ID",
                Detail = "ID must be a non-empty GUID.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var history = await searchHistoryService.GetByIdAsync(parsedId, cancellationToken);
        return history is null ? NotFound() : Ok(history);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SearchHistoryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchHistoryResponse>> Create(
        CreateSearchHistoryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await searchHistoryService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (SearchHistoryValidationException exception)
        {
            return ValidationProblem(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value));
        }
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        string id,
        UpdateSearchHistoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseId(id, out var parsedId))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid search history ID",
                Detail = "ID must be a non-empty GUID.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            var updated = await searchHistoryService.UpdateAsync(parsedId, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (SearchHistoryValidationException exception)
        {
            return ValidationProblem(exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value));
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        if (!TryParseId(id, out var parsedId))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid search history ID",
                Detail = "ID must be a non-empty GUID.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var deleted = await searchHistoryService.DeleteAsync(parsedId, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    private static bool TryParseId(string value, out Guid id)
    {
        return Guid.TryParse(value, out id) && id != Guid.Empty;
    }
}
