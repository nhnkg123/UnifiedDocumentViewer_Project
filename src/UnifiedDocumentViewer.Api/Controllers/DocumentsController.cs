using Microsoft.AspNetCore.Mvc;
using UnifiedDocumentViewer.Application.Documents;
using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Api.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController(
    IDocumentAggregationService aggregationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(DocumentSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DocumentSearchResponse>> Search(
        [FromQuery] string? vin,
        CancellationToken cancellationToken)
    {
        if (!VinValidator.TryNormalize(vin, out var normalizedVin))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid VIN",
                Detail = "VIN must contain exactly 17 alphanumeric characters and cannot contain I, O, or Q.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var correlationId = Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString();
        }

        Response.Headers["X-Correlation-ID"] = correlationId;

        var result = await aggregationService.SearchAsync(
            normalizedVin,
            correlationId,
            cancellationToken);

        if (result.AllSourcesFailed)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, result.Response);
        }

        return Ok(result.Response);
    }
}
