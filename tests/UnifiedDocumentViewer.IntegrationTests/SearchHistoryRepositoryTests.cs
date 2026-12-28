using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnifiedDocumentViewer.Domain.Entities;
using UnifiedDocumentViewer.Infrastructure.Persistence;

namespace UnifiedDocumentViewer.IntegrationTests;

public sealed class SearchHistoryRepositoryTests
{
    [Fact]
    public async Task RepositorySupportsCrudAndCascadesSourceAttemptDeletion()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DocumentViewerDbContext>()
            .UseSqlite(connection)
            .Options;

        var search = CreateSearchHistory();
        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            await dbContext.Database.MigrateAsync();
            await new SearchHistoryRepository(dbContext).AddAsync(search);
        }

        SearchHistory? created;
        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            created = await new SearchHistoryRepository(dbContext).GetByIdAsync(search.Id);
        }

        Assert.NotNull(created);
        Assert.Equal(search.Vin, created.Vin);
        Assert.Single(created.SourceAttempts);
        Assert.Equal(search.Id, created.SourceAttempts.Single().SearchHistoryId);

        IReadOnlyList<SearchHistory> all;
        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            all = await new SearchHistoryRepository(dbContext).GetAllAsync();
        }

        Assert.Single(all);
        Assert.Single(all[0].SourceAttempts);

        var updated = CreateSearchHistory(search.Id);
        updated.Vin = "2FTRX18W1XCA01234";
        updated.Outcome = "PartialSuccess";
        updated.SourceAttempts =
        [
            new SourceAttempt
            {
                Id = Guid.NewGuid(),
                SearchHistoryId = updated.Id,
                SourceSystem = "SERVICE",
                Success = false,
                HttpStatus = 504,
                AttemptCount = 2,
                DurationMs = 1500,
                ErrorCategory = "Timeout",
                SearchHistory = updated
            }
        ];

        SearchHistory? reloaded;
        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            var repository = new SearchHistoryRepository(dbContext);
            Assert.True(await repository.UpdateAsync(updated));
        }

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            reloaded = await new SearchHistoryRepository(dbContext).GetByIdAsync(search.Id);
        }

        Assert.NotNull(reloaded);
        Assert.Equal("2FTRX18W1XCA01234", reloaded.Vin);
        Assert.Equal("PartialSuccess", reloaded.Outcome);
        Assert.Single(reloaded.SourceAttempts);
        Assert.Equal("SERVICE", reloaded.SourceAttempts.Single().SourceSystem);
        Assert.Equal(search.Id, reloaded.SourceAttempts.Single().SearchHistoryId);

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            var repository = new SearchHistoryRepository(dbContext);
            Assert.True(await repository.DeleteAsync(search.Id));
        }

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            Assert.Null(await new SearchHistoryRepository(dbContext).GetByIdAsync(search.Id));
            Assert.Equal(0, await dbContext.SourceAttempts.CountAsync());
        }
    }

    [Fact]
    public async Task RepositoryReturnsMissingForNonexistentRecords()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DocumentViewerDbContext>()
            .UseSqlite(connection)
            .Options;

        var missingId = Guid.NewGuid();

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            await dbContext.Database.MigrateAsync();
        }

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            var repository = new SearchHistoryRepository(dbContext);
            Assert.Null(await repository.GetByIdAsync(missingId));
            Assert.False(await repository.UpdateAsync(CreateSearchHistory(missingId)));
            Assert.False(await repository.DeleteAsync(missingId));
        }
    }

    [Fact]
    public async Task RepositoryPaginatesNewestSearchesFirstAndUsesCancellationToken()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DocumentViewerDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            await dbContext.Database.MigrateAsync();
            var oldest = CreateSearchHistory();
            oldest.SearchedAtUtc = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
            var middle = CreateSearchHistory();
            middle.SearchedAtUtc = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);
            var newest = CreateSearchHistory();
            newest.SearchedAtUtc = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc);

            await dbContext.SearchHistories.AddRangeAsync(oldest, middle, newest);
            await dbContext.SaveChangesAsync();
        }

        await using var readContext = new DocumentViewerDbContext(options);
        var repository = new SearchHistoryRepository(readContext);
        var page = await repository.GetAllAsync(pageNumber: 1, pageSize: 2);

        Assert.Equal(2, page.Count);
        Assert.Equal("1HGCM82633A004352", page[0].Vin);
        Assert.True(page[0].SearchedAtUtc >= page[1].SearchedAtUtc);
        Assert.Single(page[0].SourceAttempts);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => repository.GetAllAsync(pageNumber: 1, pageSize: 2, cancellationToken: cancellation.Token));
    }

    private static SearchHistory CreateSearchHistory(Guid? id = null)
    {
        var search = new SearchHistory
        {
            Id = id ?? Guid.NewGuid(),
            Vin = "1HGCM82633A004352",
            SearchedAtUtc = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc),
            CorrelationId = Guid.NewGuid().ToString(),
            Outcome = "Success",
            DocumentCount = 1,
            DurationMs = 800
        };

        search.SourceAttempts =
        [
            new SourceAttempt
            {
                Id = Guid.NewGuid(),
                SearchHistoryId = search.Id,
                SourceSystem = "SALES",
                Success = true,
                HttpStatus = 200,
                AttemptCount = 1,
                DurationMs = 800,
                SearchHistory = search
            }
        ];
        return search;
    }
}
