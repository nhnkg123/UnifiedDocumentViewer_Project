using UnifiedDocumentViewer.Application.SearchHistory.Contracts;

namespace UnifiedDocumentViewer.Application.SearchHistory;

public interface ISearchHistoryService
{
    Task<IReadOnlyList<SearchHistoryResponse>> GetAllAsync(
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken cancellationToken = default);

    Task<SearchHistoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SearchHistoryResponse> CreateAsync(
        CreateSearchHistoryRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
        Guid id,
        UpdateSearchHistoryRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
