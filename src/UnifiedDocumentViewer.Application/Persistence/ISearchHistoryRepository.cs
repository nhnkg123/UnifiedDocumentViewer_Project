using SearchHistoryEntity = UnifiedDocumentViewer.Domain.Entities.SearchHistory;

namespace UnifiedDocumentViewer.Application.Persistence;

public interface ISearchHistoryRepository
{
    Task<SearchHistoryEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchHistoryEntity>> GetAllAsync(
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(SearchHistoryEntity entity, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(SearchHistoryEntity entity, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
