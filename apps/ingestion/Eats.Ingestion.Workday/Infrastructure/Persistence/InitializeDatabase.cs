using System.Text.Json;
using System.Text.RegularExpressions;
using Eats.Ingestion.Workday.Domain.JobSources;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Eats.Ingestion.Workday.Configuration;

public static class InitializeDatabase
{
    public static async Task InitializeWorkdayDatabaseAsync(
        this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<WorkdayDbContext>();

        await dbContext.Database.MigrateAsync(ct);
    }

    public static async Task SeedMissingWorkdaySourcesAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();

        var environment = scope.ServiceProvider
            .GetRequiredService<IHostEnvironment>();

        var sourceRepository = scope.ServiceProvider
            .GetRequiredService<IJobSourceRepository>();

        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(InitializeDatabase).FullName!);

        // Resolve configured source file.
        var configuredPath = configuration["WORKDAY_SOURCES"]
            ?? configuration["Workday:SourcesPath"]
            ?? throw new InvalidOperationException(
                "Workday source file path is not configured. " +
                "Set WORKDAY_SOURCES or Workday:SourcesPath.");

        var sourcePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(
                configuredPath,
                environment.ContentRootPath);

        var json = await File.ReadAllTextAsync(sourcePath, ct);

        var configuredSources =
            JsonSerializer.Deserialize<List<WorkdaySourceConfiguration>>(
                json,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException(
                $"Workday source file '{sourcePath}' must contain a JSON array.");

        // Map configured sources to domain entities.
        var jobSources = configuredSources.Select(source =>
        {
            if (string.IsNullOrWhiteSpace(source.CompanyName) ||
                string.IsNullOrWhiteSpace(source.BaseUrl))
            {
                throw new InvalidOperationException(
                    $"Workday source in '{sourcePath}' " +
                    "is missing its companyName or baseUrl.");
            }

            var browserBaseUrl = Regex.Replace(
                source.BaseUrl,
                @"/wday/cxs/[^/]+",
                "/en-US");

            return new JobSource(
                Guid.NewGuid(),
                source.CompanyName,
                source.BaseUrl,
                browserBaseUrl);
        }).ToArray();

        // Identify existing sources.
        var loadedJobSources = await sourceRepository.GetAllAsync(ct);

        var loadedKeys = loadedJobSources
            .Select(x => x.BaseUrl.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var jobSourcesToAdd = jobSources
            .Where(x => loadedKeys.Add(x.BaseUrl.Trim()))
            .ToList();

        // Persist missing sources.
        if (jobSourcesToAdd.Count > 0)
        {
            await sourceRepository.AddManyAsync(jobSourcesToAdd, ct);

            logger.LogInformation(
                "Seeded {JobSourceCount} Workday sources from {SourcePath}",
                jobSourcesToAdd.Count,
                sourcePath);
        }
    }
}

internal sealed class WorkdaySourceConfiguration
{
    public string? CompanyName { get; init; }
    public string? BaseUrl { get; init; }
}