using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Application.Documents;

public sealed record UnifiedDocumentResponse(
    string Id,
    string SourceDocumentId,
    string SourceSystem,
    string DocumentType,
    string Title,
    DateTime? PublishedAtUtc,
    string? ReferenceUrl);

public sealed record DocumentSourceStatusResponse(
    string SourceSystem,
    string Status,
    int? HttpStatus,
    long DurationMs,
    string? Error);

public sealed record DocumentSearchResponse(
    string Vin,
    IReadOnlyList<UnifiedDocumentResponse> Documents,
    IReadOnlyList<DocumentSourceStatusResponse> SourceStatus,
    string CorrelationId);

public sealed record DocumentSearchResult(
    DocumentSearchResponse Response,
    bool AllSourcesFailed);
