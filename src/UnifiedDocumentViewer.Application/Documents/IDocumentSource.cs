using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Application.Documents;

public interface IDocumentSource
{
    DocumentSourceSystem SourceSystem { get; }

    Task<DocumentSourceResult> GetDocumentsAsync(
        string normalizedVin,
        CancellationToken cancellationToken = default);
}
