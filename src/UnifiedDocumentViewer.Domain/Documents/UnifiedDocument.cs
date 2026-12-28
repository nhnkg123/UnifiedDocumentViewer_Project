namespace UnifiedDocumentViewer.Domain.Documents;

public sealed record UnifiedDocument(
    string Id,
    string SourceDocumentId,
    DocumentSourceSystem SourceSystem,
    string DocumentType,
    string Title,
    DateTime? PublishedAtUtc,
    string? ReferenceUrl);
