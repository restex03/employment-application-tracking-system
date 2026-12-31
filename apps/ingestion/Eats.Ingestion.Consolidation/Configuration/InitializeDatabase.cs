using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public static class InitializeDatabase
{
    public static async Task InitializeConsolidationDatabaseAsync(
        this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ConsolidationDbContext>();

        await dbContext.Database.MigrateAsync(ct);

    }
}