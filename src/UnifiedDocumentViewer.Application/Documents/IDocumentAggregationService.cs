namespace UnifiedDocumentViewer.Application.Documents;

public interface IDocumentAggregationService
{
    Task<DocumentSearchResult> SearchAsync(
        string vin,
        string correlationId,
        CancellationToken cancellationToken = default);
}
