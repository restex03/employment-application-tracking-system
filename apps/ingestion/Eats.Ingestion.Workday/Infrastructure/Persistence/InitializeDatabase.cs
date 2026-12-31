using System.Text.Json;
using Eats.Ingestion.Workday.Configuration;
using Eats.Ingestion.Workday.Domain.JobSources;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;


public static class InitializeDatabase
{

    public static async Task InitializeWorkdayDatabaseAsync(
        this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WorkdayDbContext>();
        await dbContext.Database.MigrateAsync(ct);
    }
    
    public static async Task SeedDefaultWorkdaySourcesIfEmpty(this WebApplication app)
    {
        // Ready JSON file path
        var configuredPath = app.Configuration["WORKDAY_SOURCES"]
            ?? app.Configuration["Workday:SourcesPath"]
            ?? throw new InvalidOperationException(
                "Workday source file path is not configured. Set WORKDAY_SOURCES or Workday:SourcesPath.");
        var sourcePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(configuredPath, app.Environment.ContentRootPath);
        var json = await File.ReadAllTextAsync(sourcePath, app.Lifetime.ApplicationStopping);
        var configuredSources = JsonSerializer.Deserialize<List<WorkdaySourceConfiguration>>(
            json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException($"Workday source file '{sourcePath}' must contain a JSON array.");

        var jobSources = configuredSources.Select(source =>
        {
            if (string.IsNullOrWhiteSpace(source.CompanyName) || string.IsNullOrWhiteSpace(source.BaseUrl))
            {
                throw new InvalidOperationException(
                    $"Workday source in '{sourcePath}' is missing its companyName or baseUrl.");
            }

            var browserBaseUrl = System.Text.RegularExpressions.Regex.Replace(
                source.BaseUrl,
                @"/wday/cxs/[^/]+",
                "/en-US");
            return new JobSource(Guid.NewGuid(), source.CompanyName, source.BaseUrl, browserBaseUrl);
        }).ToArray();

        // Read loaded job sources from DB
        await using var scope = app.Services.CreateAsyncScope();
        var sourceRepository = scope.ServiceProvider.GetRequiredService<IJobSourceRepository>();
        var loadedJobSources = await sourceRepository.GetAllAsync(app.Lifetime.ApplicationStopping);

        var loadedKeys = loadedJobSources
            .Select(x => x.BaseUrl.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var jobSourcesToAdd = jobSources
            .Where(x => !loadedKeys.Contains(x.BaseUrl.Trim()))
            .ToList();

        // Add missoing job sources
        if (jobSourcesToAdd.Any())
        {
            await sourceRepository.AddManyAsync(jobSourcesToAdd, app.Lifetime.ApplicationStopping);
            app.Logger.LogInformation("Seeded {JobSourceCount} Workday sources from {SourcePath}", jobSourcesToAdd.Count, sourcePath);    
        }
        
    }
}

internal sealed class WorkdaySourceConfiguration
{
    public string? CompanyName { get; init; }
    public string? BaseUrl { get; init; }
}