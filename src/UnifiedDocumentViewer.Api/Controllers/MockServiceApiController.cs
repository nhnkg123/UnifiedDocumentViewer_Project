using Microsoft.AspNetCore.Mvc;

namespace UnifiedDocumentViewer.Api.Controllers;

[ApiController]
[Route("mock/service")]
public sealed class MockServiceApiController : ControllerBase
{
    [HttpGet("documents/{vin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult GetDocuments(string vin)
    {
        if (vin.StartsWith("22222222222222222", StringComparison.Ordinal)
            || vin.StartsWith("33333333333333333", StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Ok(new[]
        {
            new
            {
                workOrderNumber = "WO-4001",
                kind = "WORK_ORDER",
                description = "Annual service",
                completedAt = "2025-11-03T10:15:00Z",
                referenceUrl = "https://mock-service.local/work-orders/WO-4001"
            }
        });
    }
}
