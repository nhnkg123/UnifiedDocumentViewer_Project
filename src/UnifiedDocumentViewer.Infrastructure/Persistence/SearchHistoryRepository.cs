using Microsoft.EntityFrameworkCore;
using UnifiedDocumentViewer.Application.Persistence;
using UnifiedDocumentViewer.Domain.Entities;

namespace UnifiedDocumentViewer.Infrastructure.Persistence;

public sealed class SearchHistoryRepository(DocumentViewerDbContext dbContext) : ISearchHistoryRepository
{
    public async Task<SearchHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.SearchHistories
            .AsNoTracking()
            .Include(search => search.SourceAttempts)
            .SingleOrDefaultAsync(search => search.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SearchHistory>> GetAllAsync(
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<SearchHistory> query = dbContext.SearchHistories
            .AsNoTracking()
            .Include(search => search.SourceAttempts)
            .OrderByDescending(search => search.SearchedAtUtc);

        if (pageNumber.HasValue && pageSize.HasValue)
        {
            query = query
                .Skip((pageNumber.Value - 1) * pageSize.Value)
                .Take(pageSize.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(SearchHistory entity, CancellationToken cancellationToken = default)
    {
        await dbContext.SearchHistories.AddAsync(entity, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(SearchHistory entity, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.SearchHistories
            .Include(search => search.SourceAttempts)
            .SingleOrDefaultAsync(search => search.Id == entity.Id, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        dbContext.Entry(existing).CurrentValues.SetValues(entity);
        dbContext.SourceAttempts.RemoveRange(existing.SourceAttempts);
        existing.SourceAttempts.Clear();

        foreach (var attempt in entity.SourceAttempts)
        {
            attempt.SearchHistoryId = existing.Id;
            attempt.SearchHistory = existing;
            await dbContext.SourceAttempts.AddAsync(attempt, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.SearchHistories
            .SingleOrDefaultAsync(search => search.Id == id, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        dbContext.SearchHistories.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
