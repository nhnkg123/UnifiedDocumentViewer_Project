using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace UnifiedDocumentViewer.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddDocumentViewerPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<DocumentViewerDbContext>(options => options.UseSqlite(connectionString));
        return services;
    }
}
