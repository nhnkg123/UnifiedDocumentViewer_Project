using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using UnifiedDocumentViewer.Application.Documents;
using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Infrastructure.Documents;

public sealed class SalesDocumentSource(IHttpClientFactory httpClientFactory) : IDocumentSource
{
    public DocumentSourceSystem SourceSystem => DocumentSourceSystem.Sales;

    public async Task<DocumentSourceResult> GetDocumentsAsync(
        string normalizedVin,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        using var client = httpClientFactory.CreateClient("SalesDocumentSource");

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
                "The Sales document source is unavailable.");
        }

        var payload = await response.Content.ReadFromJsonAsync<List<SalesDocumentPayload>>(
            cancellationToken: cancellationToken);

        var documents = payload?.Select(item => new UnifiedDocument(
            $"SALES:{item.DocumentId}",
            item.DocumentId,
            DocumentSourceSystem.Sales,
            item.DocumentType,
            item.Title,
            item.PublishedAt,
            item.ReferenceUrl)).ToArray() ?? [];

        return new DocumentSourceResult(
            SourceSystem,
            true,
            documents,
            (int)response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }

    private sealed class SalesDocumentPayload
    {
        public required string DocumentId { get; init; }

        public required string DocumentType { get; init; }

        public required string Title { get; init; }

        public DateTime? PublishedAt { get; init; }

        public string? ReferenceUrl { get; init; }
    }
}
