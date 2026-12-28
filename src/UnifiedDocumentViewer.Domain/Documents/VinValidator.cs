using System.Text.RegularExpressions;

namespace UnifiedDocumentViewer.Domain.Documents;

public static partial class VinValidator
{
    [GeneratedRegex("^[A-HJ-NPR-Z0-9]{17}$", RegexOptions.CultureInvariant)]
    private static partial Regex VinPattern();

    public static bool TryNormalize(string? value, out string normalizedVin)
    {
        normalizedVin = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return VinPattern().IsMatch(normalizedVin);
    }
}
