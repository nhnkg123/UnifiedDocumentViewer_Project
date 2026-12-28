namespace UnifiedDocumentViewer.Domain.Documents;

public sealed record DocumentSourceResult(
    DocumentSourceSystem SourceSystem,
    bool Success,
    IReadOnlyList<UnifiedDocument> Documents,
    int? HttpStatus = null,
    long DurationMs = 0,
    string? Error = null);
