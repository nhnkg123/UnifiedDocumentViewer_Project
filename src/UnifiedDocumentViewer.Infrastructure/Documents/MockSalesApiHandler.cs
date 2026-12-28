using System.Net;
using System.Text;

namespace UnifiedDocumentViewer.Infrastructure.Documents;

public sealed class MockSalesApiHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var vin = request.RequestUri?.Segments.LastOrDefault()?.Trim('/') ?? string.Empty;
        if (vin.StartsWith("33333333333333333", StringComparison.Ordinal))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }

        var json = $$"""
        [
          {
            "documentId": "INV-1023",
            "documentType": "INVOICE",
            "title": "Vehicle invoice",
            "publishedAt": "2025-09-12T08:30:00Z",
            "referenceUrl": "https://mock-sales.local/documents/INV-1023"
          }
        ]
        """;

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
            RequestMessage = request
        });
    }
}
