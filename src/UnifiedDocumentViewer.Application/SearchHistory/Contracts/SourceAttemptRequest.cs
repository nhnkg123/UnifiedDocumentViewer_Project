namespace UnifiedDocumentViewer.Application.SearchHistory.Contracts;

public sealed record SourceAttemptRequest
{
    public required string SourceSystem { get; init; }

    public bool Success { get; init; }

    public int? HttpStatus { get; init; }

    public int AttemptCount { get; init; }

    public long DurationMs { get; init; }

    public string? ErrorCategory { get; init; }

    public bool Cached { get; init; }
}
