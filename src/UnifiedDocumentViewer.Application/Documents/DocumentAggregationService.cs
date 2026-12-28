using System.Security.Cryptography;
using System.Text;
using UnifiedDocumentViewer.Domain.Documents;

namespace UnifiedDocumentViewer.Application.Documents;

public sealed class DocumentAggregationService : IDocumentAggregationService
{
    private readonly IReadOnlyList<IDocumentSource> _sources;
    private readonly TimeSpan _timeout;

    public DocumentAggregationService(
        IEnumerable<IDocumentSource> sources,
        TimeSpan? timeout = null)
    {
        _sources = sources.ToArray();
        _timeout = timeout ?? TimeSpan.FromSeconds(3);
    }

    public async Task<DocumentSearchResult> SearchAsync(
        string vin,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (!VinValidator.TryNormalize(vin, out var normalizedVin))
        {
            throw new ArgumentException(
                "VIN must contain exactly 17 alphanumeric characters and cannot contain I, O, or Q.",
                nameof(vin));
        }

        using var timeoutSource = new CancellationTokenSource(_timeout);
        using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutSource.Token);

        var tasks = _sources
            .Select(source => ExecuteSourceAsync(
                source,
                normalizedVin,
                cancellationToken,
                linkedSource.Token))
            .ToArray();

        await Task.WhenAll(tasks);

        var results = tasks.Select(task => task.Result).ToArray();
        var documents = results
            .Where(result => result.Success)
            .SelectMany(result => result.Documents)
            .GroupBy(CreateDuplicateFingerprint, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(document => document.PublishedAtUtc ?? DateTime.MaxValue)
            .ThenBy(document => document.Id, StringComparer.Ordinal)
            .Select(ToResponse)
            .ToArray();

        var sourceStatus = results
            .Select(result => new DocumentSourceStatusResponse(
                result.SourceSystem.ToString().ToUpperInvariant(),
                result.Success ? "AVAILABLE" : "UNAVAILABLE",
                result.HttpStatus,
                result.DurationMs,
                result.Error))
            .ToArray();

        var response = new DocumentSearchResponse(
            normalizedVin,
            documents,
            sourceStatus,
            correlationId);

        return new DocumentSearchResult(response, results.All(result => !result.Success));
    }

    private static async Task<DocumentSourceResult> ExecuteSourceAsync(
        IDocumentSource source,
        string normalizedVin,
        CancellationToken callerCancellationToken,
        CancellationToken cancellationToken)
    {
        try
        {
            return await source.GetDocumentsAsync(normalizedVin, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (callerCancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return new DocumentSourceResult(
                source.SourceSystem,
                false,
                [],
                Error: "Request timed out",
                DurationMs: 3000);
        }
        catch (Exception exception)
        {
            return new DocumentSourceResult(
                source.SourceSystem,
                false,
                [],
                Error: exception.Message,
                DurationMs: 0);
        }
    }

    private static string CreateDuplicateFingerprint(UnifiedDocument document)
    {
        var input = string.Join('|',
            document.SourceDocumentId,
            document.SourceSystem,
            document.DocumentType.Trim().ToUpperInvariant(),
            document.Title.Trim().ToUpperInvariant(),
            document.PublishedAtUtc?.ToString("O") ?? string.Empty);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    private static UnifiedDocumentResponse ToResponse(UnifiedDocument document)
    {
        return new UnifiedDocumentResponse(
            document.Id,
            document.SourceDocumentId,
            document.SourceSystem.ToString().ToUpperInvariant(),
            document.DocumentType,
            document.Title,
            document.PublishedAtUtc,
            document.ReferenceUrl);
    }
}
