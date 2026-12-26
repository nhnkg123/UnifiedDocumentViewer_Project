namespace UnifiedDocumentViewer.Application.SearchHistory.Contracts;

public sealed record CreateSearchHistoryRequest
{
    public required string Vin { get; init; }

    public DateTime SearchedAtUtc { get; init; }

    public required string CorrelationId { get; init; }

    public required string Outcome { get; init; }

    public int DocumentCount { get; init; }

    public long DurationMs { get; init; }

    public IReadOnlyCollection<SourceAttemptRequest>? SourceAttempts { get; init; } = Array.Empty<SourceAttemptRequest>();
}
