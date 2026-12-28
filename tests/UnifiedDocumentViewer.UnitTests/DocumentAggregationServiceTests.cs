using UnifiedDocumentViewer.Application.Documents;
using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.UnitTests;

public sealed class DocumentAggregationServiceTests
{
    [Fact]
    public async Task SearchAsyncStartsBothSourcesBeforeWaiting()
    {
        var salesStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var serviceStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSales = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseService = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var sales = new BlockingDocumentSource(
            DocumentSourceSystem.Sales,
            salesStarted,
            releaseSales.Task);
        var service = new BlockingDocumentSource(
            DocumentSourceSystem.Service,
            serviceStarted,
            releaseService.Task);
        var aggregation = new DocumentAggregationService([sales, service]);

        var searchTask = aggregation.SearchAsync(
            "11111111111111111",
            "correlation-concurrency");

        await Task.WhenAll(salesStarted.Task, serviceStarted.Task);

        releaseSales.TrySetResult();
        releaseService.TrySetResult();
        var result = await searchTask;

        Assert.False(result.AllSourcesFailed);
        Assert.True(sales.Started);
        Assert.True(service.Started);
        Assert.Equal(2, result.Response.Documents.Count);
    }

    [Fact]
    public async Task SearchAsyncReturnsPartialSuccessWhenOneSourceFails()
    {
        var aggregation = new DocumentAggregationService([
            new FailingDocumentSource(DocumentSourceSystem.Sales, true),
            new FailingDocumentSource(DocumentSourceSystem.Service, false)
        ]);

        var result = await aggregation.SearchAsync(
            "22222222222222222",
            "correlation-partial");

        Assert.False(result.AllSourcesFailed);
        Assert.Single(result.Response.Documents);
        Assert.Equal("SALES", result.Response.Documents[0].SourceSystem);
        Assert.Contains(
            result.Response.SourceStatus,
            status => status.SourceSystem == "SERVICE" && status.Status == "UNAVAILABLE");
    }

    [Fact]
    public async Task SearchAsyncReportsAllSourcesFailed()
    {
        var aggregation = new DocumentAggregationService([
            new FailingDocumentSource(DocumentSourceSystem.Sales, false),
            new FailingDocumentSource(DocumentSourceSystem.Service, false)
        ]);

        var result = await aggregation.SearchAsync(
            "33333333333333333",
            "correlation-failure");

        Assert.True(result.AllSourcesFailed);
        Assert.Empty(result.Response.Documents);
        Assert.Equal(2, result.Response.SourceStatus.Count);
    }

    [Fact]
    public async Task SearchAsyncRejectsInvalidVin()
    {
        var source = new FailingDocumentSource(DocumentSourceSystem.Sales, true);
        var aggregation = new DocumentAggregationService([source]);

        await Assert.ThrowsAsync<ArgumentException>(
            () => aggregation.SearchAsync("INVALID", "correlation-invalid"));

        Assert.False(source.Started);
    }

    [Fact]
    public async Task SearchAsyncPropagatesCallerCancellation()
    {
        var source = new CancellationDocumentSource();
        var aggregation = new DocumentAggregationService([source]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => aggregation.SearchAsync(
                "55555555555555555",
                "correlation-cancelled",
                cancellation.Token));
    }

    [Fact]
    public async Task SearchAsyncRemovesDuplicateDocumentsAcrossSourcesByFingerprint()
    {
        var duplicate = new UnifiedDocument(
            "SALES:INV-1",
            "INV-1",
            DocumentSourceSystem.Sales,
            "INVOICE",
            "Vehicle invoice",
            new DateTime(2025, 9, 12, 0, 0, 0, DateTimeKind.Utc),
            null);

        var aggregation = new DocumentAggregationService([
            new FixedDocumentSource(DocumentSourceSystem.Sales, duplicate),
            new FixedDocumentSource(
                DocumentSourceSystem.Service,
                duplicate with
                {
                    Id = "SERVICE:INV-1",
                    SourceSystem = DocumentSourceSystem.Service
                })
        ]);

        var result = await aggregation.SearchAsync(
            "44444444444444444",
            "correlation-deduplicate");

        Assert.Equal(2, result.Response.Documents.Count);
    }

    private sealed class BlockingDocumentSource(
        DocumentSourceSystem sourceSystem,
        TaskCompletionSource started,
        Task release) : IDocumentSource
    {
        public DocumentSourceSystem SourceSystem => sourceSystem;

        public bool Started { get; private set; }

        public async Task<DocumentSourceResult> GetDocumentsAsync(
            string normalizedVin,
            CancellationToken cancellationToken = default)
        {
            Started = true;
            started.TrySetResult();
            await release.WaitAsync(cancellationToken);
            return new DocumentSourceResult(
                sourceSystem,
                true,
                [
                    new UnifiedDocument(
                        $"{sourceSystem}:{normalizedVin}",
                        normalizedVin,
                        sourceSystem,
                        "TEST",
                        $"Document from {sourceSystem}",
                        null,
                        null)
                ],
                200,
                10);
        }
    }

    private sealed class FailingDocumentSource(
        DocumentSourceSystem sourceSystem,
        bool succeeds) : IDocumentSource
    {
        public DocumentSourceSystem SourceSystem => sourceSystem;

        public bool Started { get; private set; }

        public Task<DocumentSourceResult> GetDocumentsAsync(
            string normalizedVin,
            CancellationToken cancellationToken = default)
        {
            Started = true;
            if (succeeds)
            {
                return Task.FromResult(new DocumentSourceResult(
                    sourceSystem,
                    true,
                    [
                        new UnifiedDocument(
                            $"{sourceSystem}:DOCUMENT-1",
                            "DOCUMENT-1",
                            sourceSystem,
                            "TEST",
                            $"Document from {sourceSystem}",
                            null,
                            null)
                    ],
                    200,
                    10));
            }

            return Task.FromResult(new DocumentSourceResult(
                sourceSystem,
                false,
                [],
                503,
                10,
                "Source unavailable"));
        }
    }

    private sealed class CancellationDocumentSource : IDocumentSource
    {
        public DocumentSourceSystem SourceSystem => DocumentSourceSystem.Sales;

        public async Task<DocumentSourceResult> GetDocumentsAsync(
            string normalizedVin,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new DocumentSourceResult(SourceSystem, true, [], 200, 0);
        }
    }

    private sealed class FixedDocumentSource(
        DocumentSourceSystem sourceSystem,
        UnifiedDocument document) : IDocumentSource
    {
        public DocumentSourceSystem SourceSystem => sourceSystem;

        public Task<DocumentSourceResult> GetDocumentsAsync(
            string normalizedVin,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new DocumentSourceResult(
                sourceSystem,
                true,
                [document],
                200,
                10));
        }
    }
}
