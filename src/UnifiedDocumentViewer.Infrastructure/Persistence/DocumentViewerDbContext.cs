using Microsoft.EntityFrameworkCore;
using UnifiedDocumentViewer.Infrastructure.Persistence.Entities;

namespace UnifiedDocumentViewer.Infrastructure.Persistence;

public sealed class DocumentViewerDbContext(DbContextOptions<DocumentViewerDbContext> options) : DbContext(options)
{
    public DbSet<SearchHistory> SearchHistories => Set<SearchHistory>();

    public DbSet<SourceAttempt> SourceAttempts => Set<SourceAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SearchHistory>(entity =>
        {
            entity.HasKey(search => search.Id);
            entity.Property(search => search.Vin).HasMaxLength(17).IsRequired();
            entity.Property(search => search.SearchedAtUtc).IsRequired();
            entity.Property(search => search.CorrelationId).HasMaxLength(100).IsRequired();
            entity.Property(search => search.Outcome).HasMaxLength(30).IsRequired();
            entity.HasIndex(search => new { search.Vin, search.SearchedAtUtc });
        });

        modelBuilder.Entity<SourceAttempt>(entity =>
        {
            entity.HasKey(attempt => attempt.Id);
            entity.Property(attempt => attempt.SourceSystem).HasMaxLength(30).IsRequired();
            entity.Property(attempt => attempt.ErrorCategory).HasMaxLength(50);
            entity.HasIndex(attempt => attempt.SearchHistoryId);
            entity.HasOne(attempt => attempt.SearchHistory)
                .WithMany(search => search.SourceAttempts)
                .HasForeignKey(attempt => attempt.SearchHistoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
