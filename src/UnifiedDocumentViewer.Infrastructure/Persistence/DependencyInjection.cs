using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UnifiedDocumentViewer.Application.Persistence;

namespace UnifiedDocumentViewer.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddDocumentViewerPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<DocumentViewerDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<ISearchHistoryRepository, SearchHistoryRepository>();
        return services;
    }
}
