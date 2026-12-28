using Microsoft.Extensions.DependencyInjection;
using UnifiedDocumentViewer.Application.Documents;
using UnifiedDocumentViewer.Infrastructure.Documents;

namespace UnifiedDocumentViewer.IntegrationTests;

public sealed class DocumentAggregationServiceTests
{
    [Fact]
    public async Task MockHttpSourcesAggregateDocuments()
    {
        await using var provider = BuildProvider();
        var aggregation = provider.GetRequiredService<IDocumentAggregationService>();

        var result = await aggregation.SearchAsync(
            "11111111111111111",
            "integration-correlation");

        Assert.False(result.AllSourcesFailed);
        Assert.Equal(2, result.Response.Documents.Count);
        Assert.Contains(result.Response.Documents, document => document.SourceSystem == "SALES");
        Assert.Contains(result.Response.Documents, document => document.SourceSystem == "SERVICE");
        Assert.All(result.Response.SourceStatus, status => Assert.Equal("AVAILABLE", status.Status));
    }

    [Fact]
    public async Task MockHttpSourcesReturnPartialSuccess()
    {
        await using var provider = BuildProvider();
        var aggregation = provider.GetRequiredService<IDocumentAggregationService>();

        var result = await aggregation.SearchAsync(
            "22222222222222222",
            "integration-partial");

        Assert.False(result.AllSourcesFailed);
        Assert.Single(result.Response.Documents);
        Assert.Contains(
            result.Response.SourceStatus,
            status => status.SourceSystem == "SERVICE" && status.Status == "UNAVAILABLE");
    }

    [Fact]
    public async Task MockHttpSourcesReturnAllSourcesFailed()
    {
        await using var provider = BuildProvider();
        var aggregation = provider.GetRequiredService<IDocumentAggregationService>();

        var result = await aggregation.SearchAsync(
            "33333333333333333",
            "integration-failure");

        Assert.True(result.AllSourcesFailed);
        Assert.Empty(result.Response.Documents);
        Assert.All(
            result.Response.SourceStatus,
            status => Assert.Equal("UNAVAILABLE", status.Status));
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDocumentSources();
        return services.BuildServiceProvider();
    }
}
