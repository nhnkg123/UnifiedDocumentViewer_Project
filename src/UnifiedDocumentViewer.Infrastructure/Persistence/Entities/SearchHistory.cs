namespace UnifiedDocumentViewer.Infrastructure.Persistence.Entities;

public sealed class SearchHistory
{
    public Guid Id { get; set; }

    public required string Vin { get; set; }

    public DateTime SearchedAtUtc { get; set; }

    public required string CorrelationId { get; set; }

    public required string Outcome { get; set; }

    public int DocumentCount { get; set; }

    public long DurationMs { get; set; }

    public ICollection<SourceAttempt> SourceAttempts { get; set; } = new List<SourceAttempt>();
}
