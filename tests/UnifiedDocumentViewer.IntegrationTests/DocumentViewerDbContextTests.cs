using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnifiedDocumentViewer.Infrastructure.Persistence;
using UnifiedDocumentViewer.Infrastructure.Persistence.Entities;

namespace UnifiedDocumentViewer.IntegrationTests;

public sealed class DocumentViewerDbContextTests
{
    [Fact]
    public async Task MigrationsCreateSchemaAndPersistSearchWithSourceAttempts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<DocumentViewerDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            await dbContext.Database.MigrateAsync();

            var search = new SearchHistory
            {
                Id = Guid.NewGuid(),
                Vin = "1HGCM82633A004352",
                SearchedAtUtc = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid().ToString(),
                Outcome = "PartialSuccess",
                DocumentCount = 2,
                DurationMs = 1200,
                SourceAttempts =
                [
                    new SourceAttempt
                    {
                        Id = Guid.NewGuid(),
                        SourceSystem = "SALES",
                        Success = true,
                        AttemptCount = 1,
                        DurationMs = 800
                    },
                    new SourceAttempt
                    {
                        Id = Guid.NewGuid(),
                        SourceSystem = "SERVICE",
                        Success = false,
                        HttpStatus = 504,
                        AttemptCount = 2,
                        DurationMs = 1200,
                        ErrorCategory = "Timeout"
                    }
                ]
            };

            dbContext.SearchHistories.Add(search);
            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = new DocumentViewerDbContext(options))
        {
            var savedSearch = await dbContext.SearchHistories
                .Include(item => item.SourceAttempts)
                .SingleAsync();

            Assert.Equal("1HGCM82633A004352", savedSearch.Vin);
            Assert.Equal("PartialSuccess", savedSearch.Outcome);
            Assert.Equal(2, savedSearch.SourceAttempts.Count);
            Assert.Contains(savedSearch.SourceAttempts, attempt => attempt.ErrorCategory == "Timeout");
        }
    }
}
