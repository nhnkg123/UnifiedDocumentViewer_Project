namespace UnifiedDocumentViewer.Infrastructure.Persistence.Entities;

public sealed class SourceAttempt
{
    public Guid Id { get; set; }

    public Guid SearchHistoryId { get; set; }

    public required string SourceSystem { get; set; }

    public bool Success { get; set; }

    public int? HttpStatus { get; set; }

    public int AttemptCount { get; set; }

    public long DurationMs { get; set; }

    public string? ErrorCategory { get; set; }

    public bool Cached { get; set; }

    public SearchHistory SearchHistory { get; set; } = null!;
}
