using Microsoft.Extensions.DependencyInjection;
using UnifiedDocumentViewer.Application.Documents;

namespace UnifiedDocumentViewer.Infrastructure.Documents;

public static class DocumentSourceDependencyInjection
{
    public static IServiceCollection AddDocumentSources(this IServiceCollection services)
    {
        services.AddHttpClient("SalesDocumentSource", client =>
        {
            client.BaseAddress = new Uri("https://mock-sales.local/");
            client.Timeout = TimeSpan.FromSeconds(3);
        }).ConfigurePrimaryHttpMessageHandler(() => new MockSalesApiHandler());

        services.AddHttpClient("ServiceDocumentSource", client =>
        {
            client.BaseAddress = new Uri("https://mock-service.local/");
            client.Timeout = TimeSpan.FromSeconds(3);
        }).ConfigurePrimaryHttpMessageHandler(() => new MockServiceApiHandler());

        services.AddSingleton<IDocumentSource>(provider =>
            new SalesDocumentSource(provider.GetRequiredService<IHttpClientFactory>()));
        services.AddSingleton<IDocumentSource>(provider =>
            new ServiceDocumentSource(provider.GetRequiredService<IHttpClientFactory>()));

        services.AddScoped<IDocumentAggregationService, DocumentAggregationService>();
        return services;
    }
}
