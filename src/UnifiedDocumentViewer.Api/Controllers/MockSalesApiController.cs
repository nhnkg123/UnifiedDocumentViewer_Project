using Microsoft.AspNetCore.Mvc;

namespace UnifiedDocumentViewer.Api.Controllers;

[ApiController]
[Route("mock/sales")]
public sealed class MockSalesApiController : ControllerBase
{
    [HttpGet("documents/{vin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult GetDocuments(string vin)
    {
        if (vin.StartsWith("33333333333333333", StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Ok(new[]
        {
            new
            {
                documentId = "INV-1023",
                documentType = "INVOICE",
                title = "Vehicle invoice",
                publishedAt = "2025-09-12T08:30:00Z",
                referenceUrl = "https://mock-sales.local/documents/INV-1023"
            }
        });
    }
}
