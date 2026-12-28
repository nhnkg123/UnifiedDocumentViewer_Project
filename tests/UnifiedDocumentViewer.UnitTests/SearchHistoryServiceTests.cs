using UnifiedDocumentViewer.Application.Persistence;
using UnifiedDocumentViewer.Application.SearchHistory;
using UnifiedDocumentViewer.Application.SearchHistory.Contracts;
using UnifiedDocumentViewer.Domain.Entities;

namespace UnifiedDocumentViewer.UnitTests;

public sealed class SearchHistoryServiceTests
{
    [Fact]
    public async Task CreateAsyncNormalizesVinAndAssociatesSourceAttempts()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);

        var created = await service.CreateAsync(CreateRequest());

        Assert.Equal("1HGCM82633A004352", created.Vin);
        Assert.Single(created.SourceAttempts);
        Assert.Equal(created.Id, repository.Items.Single().SourceAttempts.Single().SearchHistoryId);
        Assert.Equal(created.Id, repository.Items.Single().SourceAttempts.Single().SearchHistory.Id);
    }

    [Fact]
    public async Task GetAllAsyncReturnsRepositoryRecords()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        await service.CreateAsync(CreateRequest());

        var histories = await service.GetAllAsync();

        Assert.Single(histories);
        Assert.Equal("Success", histories[0].Outcome);
    }

    [Fact]
    public async Task GetAllAsyncAppliesPaginationArguments()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        await service.CreateAsync(CreateRequest());

        var histories = await service.GetAllAsync(pageNumber: 1, pageSize: 25);

        Assert.Single(histories);
        Assert.Equal(1, repository.LastPageNumber);
        Assert.Equal(25, repository.LastPageSize);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAllAsyncRejectsInvalidPaging(int pageNumber, int pageSize)
    {
        var service = new SearchHistoryService(new FakeSearchHistoryRepository());

        var exception = await Assert.ThrowsAsync<SearchHistoryValidationException>(
            () => service.GetAllAsync(pageNumber, pageSize));

        Assert.True(exception.Errors.ContainsKey("pageNumber") || exception.Errors.ContainsKey("pageSize"));
    }

    [Fact]
    public async Task GetAllAsyncRejectsIncompletePaging()
    {
        var service = new SearchHistoryService(new FakeSearchHistoryRepository());

        var exception = await Assert.ThrowsAsync<SearchHistoryValidationException>(
            () => service.GetAllAsync(pageNumber: 1, pageSize: null));

        Assert.Contains("pageSize", exception.Errors.Keys);
    }

    [Fact]
    public async Task GetByIdAsyncReturnsMatchingRecordAndMissingRecordAsNull()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        var created = await service.CreateAsync(CreateRequest());

        Assert.Equal(created.Id, (await service.GetByIdAsync(created.Id))?.Id);
        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateAsyncReplacesRecordAndItsSourceAttempts()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        var created = await service.CreateAsync(CreateRequest());
        var update = new UpdateSearchHistoryRequest
        {
            Vin = "2FTRX18W1XCA01234",
            SearchedAtUtc = DateTime.UtcNow,
            CorrelationId = "updated-correlation",
            Outcome = "PartialSuccess",
            DocumentCount = 3,
            DurationMs = 1500,
            SourceAttempts =
            [
                new SourceAttemptRequest
                {
                    SourceSystem = "SERVICE",
                    Success = false,
                    HttpStatus = 504,
                    AttemptCount = 2,
                    DurationMs = 1500,
                    ErrorCategory = "Timeout"
                }
            ]
        };

        var updated = await service.UpdateAsync(created.Id, update);
        var loaded = await service.GetByIdAsync(created.Id);

        Assert.True(updated);
        Assert.Equal("2FTRX18W1XCA01234", loaded?.Vin);
        Assert.Equal("PartialSuccess", loaded?.Outcome);
        Assert.Single(loaded!.SourceAttempts);
        Assert.Equal("SERVICE", loaded.SourceAttempts[0].SourceSystem);
        Assert.Equal(created.Id, repository.Items.Single().SourceAttempts.Single().SearchHistoryId);
    }

    [Fact]
    public async Task UpdateAndDeleteReturnFalseForMissingRecords()
    {
        var service = new SearchHistoryService(new FakeSearchHistoryRepository());
        var missingId = Guid.NewGuid();

        Assert.False(await service.UpdateAsync(missingId, CreateUpdateRequest()));
        Assert.False(await service.DeleteAsync(missingId));
    }

    [Fact]
    public async Task DeleteAsyncRemovesExistingRecord()
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        var created = await service.CreateAsync(CreateRequest());

        Assert.True(await service.DeleteAsync(created.Id));
        Assert.Empty(await service.GetAllAsync());
    }

    [Theory]
    [InlineData("not-a-vin")]
    [InlineData("1HGCM82633A00435I")]
    [InlineData("1HGCM82633A00435O")]
    [InlineData("1HGCM82633A00435Q")]
    public async Task CreateAsyncRejectsInvalidVin(string vin)
    {
        var repository = new FakeSearchHistoryRepository();
        var service = new SearchHistoryService(repository);
        var request = CreateRequest() with { Vin = vin };

        var exception = await Assert.ThrowsAsync<SearchHistoryValidationException>(
            () => service.CreateAsync(request));

        Assert.Contains("vin", exception.Errors.Keys);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task CreateAsyncRejectsInvalidRequiredValuesAndDuplicateSources()
    {
        var service = new SearchHistoryService(new FakeSearchHistoryRepository());
        var request = CreateRequest() with
        {
            CorrelationId = " ",
            DocumentCount = -1,
            SourceAttempts =
            [
                new SourceAttemptRequest { SourceSystem = "SALES", AttemptCount = 1 },
                new SourceAttemptRequest { SourceSystem = "sales", AttemptCount = 1 }
            ]
        };

        var exception = await Assert.ThrowsAsync<SearchHistoryValidationException>(
            () => service.CreateAsync(request));

        Assert.Contains("correlationId", exception.Errors.Keys);
        Assert.Contains("documentCount", exception.Errors.Keys);
        Assert.Contains("sourceAttempts[1].sourceSystem", exception.Errors.Keys);
    }

    [Fact]
    public async Task GetByIdAsyncRejectsEmptyId()
    {
        var service = new SearchHistoryService(new FakeSearchHistoryRepository());

        var exception = await Assert.ThrowsAsync<SearchHistoryValidationException>(
            () => service.GetByIdAsync(Guid.Empty));

        Assert.Contains("id", exception.Errors.Keys);
    }

    private static CreateSearchHistoryRequest CreateRequest()
    {
        return new CreateSearchHistoryRequest
        {
            Vin = " 1hgcm82633a004352 ",
            SearchedAtUtc = DateTime.UtcNow,
            CorrelationId = "correlation-123",
            Outcome = "Success",
            DocumentCount = 1,
            DurationMs = 800,
            SourceAttempts =
            [
                new SourceAttemptRequest
                {
                    SourceSystem = "SALES",
                    Success = true,
                    HttpStatus = 200,
                    AttemptCount = 1,
                    DurationMs = 800
                }
            ]
        };
    }

    private static UpdateSearchHistoryRequest CreateUpdateRequest()
    {
        return new UpdateSearchHistoryRequest
        {
            Vin = "1HGCM82633A004352",
            SearchedAtUtc = DateTime.UtcNow,
            CorrelationId = "correlation-123",
            Outcome = "Success",
            DocumentCount = 0,
            DurationMs = 0,
            SourceAttempts = []
        };
    }

    private sealed class FakeSearchHistoryRepository : ISearchHistoryRepository
    {
        public List<SearchHistory> Items { get; } = [];
        public int? LastPageNumber { get; private set; }
        public int? LastPageSize { get; private set; }

        public Task<SearchHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Items.SingleOrDefault(item => item.Id == id));
        }

        public Task<IReadOnlyList<SearchHistory>> GetAllAsync(
            int? pageNumber = null,
            int? pageSize = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastPageNumber = pageNumber;
            LastPageSize = pageSize;

            if (pageNumber.HasValue && pageSize.HasValue)
            {
                var startIndex = (pageNumber.Value - 1) * pageSize.Value;
                var pagedItems = Items
                    .Skip(startIndex)
                    .Take(pageSize.Value)
                    .ToArray();
                return Task.FromResult<IReadOnlyList<SearchHistory>>(pagedItems);
            }

            return Task.FromResult<IReadOnlyList<SearchHistory>>(Items.ToArray());
        }

        public Task AddAsync(SearchHistory entity, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Items.Add(entity);
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(SearchHistory entity, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var index = Items.FindIndex(item => item.Id == entity.Id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            Items[index] = entity;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = Items.SingleOrDefault(history => history.Id == id);
            if (item is null)
            {
                return Task.FromResult(false);
            }

            Items.Remove(item);
            return Task.FromResult(true);
        }
    }
}
