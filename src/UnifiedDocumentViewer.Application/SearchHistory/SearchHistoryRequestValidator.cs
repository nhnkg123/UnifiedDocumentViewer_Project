using System.Text.RegularExpressions;
using UnifiedDocumentViewer.Application.SearchHistory.Contracts;

namespace UnifiedDocumentViewer.Application.SearchHistory;

internal static partial class SearchHistoryRequestValidator
{
    [GeneratedRegex("^[A-HJ-NPR-Z0-9]{17}$", RegexOptions.CultureInvariant)]
    private static partial Regex VinPattern();

    public static string NormalizeAndValidate(
        string? vin,
        DateTime searchedAtUtc,
        string? correlationId,
        string? outcome,
        int documentCount,
        long durationMs,
        IReadOnlyCollection<SourceAttemptRequest>? sourceAttempts,
        Guid? id = null)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var normalizedVin = vin?.Trim().ToUpperInvariant();

        if (id == Guid.Empty)
        {
            AddError(errors, "id", "ID must not be empty.");
        }

        if (normalizedVin is null || !VinPattern().IsMatch(normalizedVin))
        {
            AddError(errors, "vin", "VIN must be 17 alphanumeric characters and cannot contain I, O, or Q.");
        }

        if (searchedAtUtc == default)
        {
            AddError(errors, "searchedAtUtc", "SearchedAtUtc is required.");
        }

        if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Trim().Length > 100)
        {
            AddError(errors, "correlationId", "CorrelationId is required and must not exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(outcome) || outcome.Trim().Length > 30)
        {
            AddError(errors, "outcome", "Outcome is required and must not exceed 30 characters.");
        }

        if (documentCount < 0)
        {
            AddError(errors, "documentCount", "DocumentCount cannot be negative.");
        }

        if (durationMs < 0)
        {
            AddError(errors, "durationMs", "DurationMs cannot be negative.");
        }

        if (sourceAttempts is null)
        {
            AddError(errors, "sourceAttempts", "SourceAttempts must not be null.");
        }
        else
        {
            var seenSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var index = 0;
            foreach (var attempt in sourceAttempts)
            {
                var prefix = $"sourceAttempts[{index}]";
                if (attempt is null)
                {
                    AddError(errors, prefix, "Source attempt must not be null.");
                    index++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(attempt.SourceSystem) || attempt.SourceSystem.Trim().Length > 30)
                {
                    AddError(errors, $"{prefix}.sourceSystem", "SourceSystem is required and must not exceed 30 characters.");
                }
                else if (!seenSources.Add(attempt.SourceSystem.Trim()))
                {
                    AddError(errors, $"{prefix}.sourceSystem", "A source system may appear only once per search history.");
                }

                if (attempt.AttemptCount < 1)
                {
                    AddError(errors, $"{prefix}.attemptCount", "AttemptCount must be at least 1.");
                }

                if (attempt.DurationMs < 0)
                {
                    AddError(errors, $"{prefix}.durationMs", "DurationMs cannot be negative.");
                }

                if (attempt.HttpStatus is < 100 or > 599)
                {
                    AddError(errors, $"{prefix}.httpStatus", "HttpStatus must be between 100 and 599.");
                }

                if (attempt.ErrorCategory?.Length > 50)
                {
                    AddError(errors, $"{prefix}.errorCategory", "ErrorCategory must not exceed 50 characters.");
                }

                index++;
            }
        }

        if (errors.Count > 0)
        {
            throw new SearchHistoryValidationException(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal));
        }

        return normalizedVin!;
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var messages))
        {
            messages = [];
            errors.Add(key, messages);
        }

        messages.Add(message);
    }
}
