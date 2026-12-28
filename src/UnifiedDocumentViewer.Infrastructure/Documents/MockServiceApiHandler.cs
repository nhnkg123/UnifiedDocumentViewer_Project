using System.Net;
using System.Text;

namespace UnifiedDocumentViewer.Infrastructure.Documents;

public sealed class MockServiceApiHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var vin = request.RequestUri?.Segments.LastOrDefault()?.Trim('/') ?? string.Empty;
        if (vin.StartsWith("22222222222222222", StringComparison.Ordinal)
            || vin.StartsWith("33333333333333333", StringComparison.Ordinal))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }

        var json = $$"""
        [
          {
            "workOrderNumber": "WO-4001",
            "kind": "WORK_ORDER",
            "description": "Annual service",
            "completedAt": "2025-11-03T10:15:00Z",
            "referenceUrl": "https://mock-service.local/work-orders/WO-4001"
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
