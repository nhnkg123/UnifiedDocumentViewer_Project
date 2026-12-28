using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using UnifiedDocumentViewer.Application.Documents;
using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Infrastructure.Documents;

public sealed class ServiceDocumentSource(IHttpClientFactory httpClientFactory) : IDocumentSource
{
    public DocumentSourceSystem SourceSystem => DocumentSourceSystem.Service;

    public async Task<DocumentSourceResult> GetDocumentsAsync(
        string normalizedVin,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        using var client = httpClientFactory.CreateClient("ServiceDocumentSource");

        using var response = await client.GetAsync(
            $"documents/{normalizedVin}",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new DocumentSourceResult(
                SourceSystem,
                false,
                [],
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                "The Service document source is unavailable.");
        }

        var payload = await response.Content.ReadFromJsonAsync<List<ServiceDocumentPayload>>(
            cancellationToken: cancellationToken);

        var documents = payload?.Select(item => new UnifiedDocument(
            $"SERVICE:{item.WorkOrderNumber}",
            item.WorkOrderNumber,
            DocumentSourceSystem.Service,
            item.Kind,
            item.Description,
            item.CompletedAt,
            item.ReferenceUrl)).ToArray() ?? [];

        return new DocumentSourceResult(
            SourceSystem,
            true,
            documents,
            (int)response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }

    private sealed class ServiceDocumentPayload
    {
        public required string WorkOrderNumber { get; init; }

        public required string Kind { get; init; }

        public required string Description { get; init; }

        public DateTime? CompletedAt { get; init; }

        public string? ReferenceUrl { get; init; }
    }
}
