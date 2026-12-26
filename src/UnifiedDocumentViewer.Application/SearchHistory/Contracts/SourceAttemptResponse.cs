namespace UnifiedDocumentViewer.Application.SearchHistory.Contracts;

public sealed record SourceAttemptResponse(
    Guid Id,
    string SourceSystem,
    bool Success,
    int? HttpStatus,
    int AttemptCount,
    long DurationMs,
    string? ErrorCategory,
    bool Cached);
