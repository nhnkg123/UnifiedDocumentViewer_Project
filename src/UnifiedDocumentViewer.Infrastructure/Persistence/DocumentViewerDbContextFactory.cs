using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UnifiedDocumentViewer.Infrastructure.Persistence;

public sealed class DocumentViewerDbContextFactory : IDesignTimeDbContextFactory<DocumentViewerDbContext>
{
    public DocumentViewerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DocumentViewerDbContext>()
            .UseSqlite("Data Source=unified-documents.db")
            .Options;

        return new DocumentViewerDbContext(options);
    }
}
