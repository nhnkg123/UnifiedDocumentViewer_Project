using UnifiedDocumentViewer.Application.Persistence;
using UnifiedDocumentViewer.Application.SearchHistory.Contracts;
using SearchHistoryEntity = UnifiedDocumentViewer.Domain.Entities.SearchHistory;
using SourceAttemptEntity = UnifiedDocumentViewer.Domain.Entities.SourceAttempt;

namespace UnifiedDocumentViewer.Application.SearchHistory;

public sealed class SearchHistoryService(ISearchHistoryRepository repository) : ISearchHistoryService
{
    public async Task<IReadOnlyList<SearchHistoryResponse>> GetAllAsync(
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePaging(pageNumber, pageSize);
        var entities = await repository.GetAllAsync(pageNumber, pageSize, cancellationToken);
        return entities.Select(ToResponse).ToArray();
    }

    public async Task<SearchHistoryResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ValidateId(id);
        var entity = await repository.GetByIdAsync(id, cancellationToken);
        return entity is null ? null : ToResponse(entity);
    }

    public async Task<SearchHistoryResponse> CreateAsync(
        CreateSearchHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var vin = SearchHistoryRequestValidator.NormalizeAndValidate(
            request.Vin,
            request.SearchedAtUtc,
            request.CorrelationId,
            request.Outcome,
            request.DocumentCount,
            request.DurationMs,
            request.SourceAttempts);

        var entity = MapEntity(Guid.NewGuid(), vin, request);
        await repository.AddAsync(entity, cancellationToken);
        return ToResponse(entity);
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        UpdateSearchHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateId(id);
        var vin = SearchHistoryRequestValidator.NormalizeAndValidate(
            request.Vin,
            request.SearchedAtUtc,
            request.CorrelationId,
            request.Outcome,
            request.DocumentCount,
            request.DurationMs,
            request.SourceAttempts,
            id);

        var entity = MapEntity(id, vin, request);
        return await repository.UpdateAsync(entity, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        ValidateId(id);
        return await repository.DeleteAsync(id, cancellationToken);
    }

    private static void ValidateId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new SearchHistoryValidationException(
                new Dictionary<string, string[]> { ["id"] = ["ID must not be empty."] });
        }
    }

    private static void ValidatePaging(int? pageNumber, int? pageSize)
    {
        if (pageNumber is null && pageSize is null)
        {
            return;
        }

        var errors = new Dictionary<string, string[]>();

        if (pageNumber is null or < 1)
        {
            errors["pageNumber"] = ["PageNumber must be at least 1 when pagination is requested."];
        }

        if (pageSize is null or < 1 or > 100)
        {
            errors["pageSize"] = ["PageSize must be between 1 and 100 when pagination is requested."];
        }

        if (errors.Count > 0)
        {
            throw new SearchHistoryValidationException(errors);
        }
    }

    private static SearchHistoryEntity MapEntity(
        Guid id,
        string normalizedVin,
        CreateSearchHistoryRequest request)
    {
        var entity = new SearchHistoryEntity
        {
            Id = id,
            Vin = normalizedVin,
            SearchedAtUtc = request.SearchedAtUtc,
            CorrelationId = request.CorrelationId.Trim(),
            Outcome = request.Outcome.Trim(),
            DocumentCount = request.DocumentCount,
            DurationMs = request.DurationMs
        };

        entity.SourceAttempts = MapSourceAttempts(entity.Id, entity, request.SourceAttempts!);
        return entity;
    }

    private static SearchHistoryEntity MapEntity(
        Guid id,
        string normalizedVin,
        UpdateSearchHistoryRequest request)
    {
        var entity = new SearchHistoryEntity
        {
            Id = id,
            Vin = normalizedVin,
            SearchedAtUtc = request.SearchedAtUtc,
            CorrelationId = request.CorrelationId.Trim(),
            Outcome = request.Outcome.Trim(),
            DocumentCount = request.DocumentCount,
            DurationMs = request.DurationMs
        };

        entity.SourceAttempts = MapSourceAttempts(entity.Id, entity, request.SourceAttempts!);
        return entity;
    }

    private static List<SourceAttemptEntity> MapSourceAttempts(
        Guid searchHistoryId,
        SearchHistoryEntity searchHistory,
        IEnumerable<SourceAttemptRequest> requests)
    {
        return requests.Select(request => new SourceAttemptEntity
        {
            Id = Guid.NewGuid(),
            SearchHistoryId = searchHistoryId,
            SourceSystem = request.SourceSystem.Trim(),
            Success = request.Success,
            HttpStatus = request.HttpStatus,
            AttemptCount = request.AttemptCount,
            DurationMs = request.DurationMs,
            ErrorCategory = request.ErrorCategory?.Trim(),
            Cached = request.Cached,
            SearchHistory = searchHistory
        }).ToList();
    }

    private static SearchHistoryResponse ToResponse(SearchHistoryEntity entity)
    {
        return new SearchHistoryResponse(
            entity.Id,
            entity.Vin,
            entity.SearchedAtUtc,
            entity.CorrelationId,
            entity.Outcome,
            entity.DocumentCount,
            entity.DurationMs,
            entity.SourceAttempts
                .Select(attempt => new SourceAttemptResponse(
                    attempt.Id,
                    attempt.SourceSystem,
                    attempt.Success,
                    attempt.HttpStatus,
                    attempt.AttemptCount,
                    attempt.DurationMs,
                    attempt.ErrorCategory,
                    attempt.Cached))
                .ToArray());
    }
}
