namespace UnifiedDocumentViewer.Application.SearchHistory.Contracts;

public sealed record SearchHistoryResponse(
    Guid Id,
    string Vin,
    DateTime SearchedAtUtc,
    string CorrelationId,
    string Outcome,
    int DocumentCount,
    long DurationMs,
    IReadOnlyList<SourceAttemptResponse> SourceAttempts);
