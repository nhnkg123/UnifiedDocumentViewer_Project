namespace UnifiedDocumentViewer.Application.SearchHistory;

public sealed class SearchHistoryValidationException(
    IReadOnlyDictionary<string, string[]> errors) : Exception("The search history request is invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
