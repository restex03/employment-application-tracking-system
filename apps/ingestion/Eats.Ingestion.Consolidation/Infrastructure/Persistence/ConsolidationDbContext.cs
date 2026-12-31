using Eats.Ingestion.Consolidation.Domain;
using Microsoft.EntityFrameworkCore;

internal sealed class ConsolidationDbContext(
    DbContextOptions<ConsolidationDbContext> options)
    : DbContext(options)
{
    internal DbSet<PublishedJobPost> JobPosts =>
        Set<PublishedJobPost>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("consolidation");

        modelBuilder.Entity<PublishedJobPost>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("PublishedJobPosts", "consolidation");
        });
    }
}