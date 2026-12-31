using Microsoft.EntityFrameworkCore;

internal sealed class ConsolidationDbContext(
    DbContextOptions<ConsolidationDbContext> options)
    : DbContext(options)
{
    internal DbSet<JobPostReadModel> JobPosts =>
        Set<JobPostReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("consolidation");

        modelBuilder.Entity<JobPostReadModel>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("JobPosts", "consolidation");
        });
    }
}