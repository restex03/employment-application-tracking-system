using System.Net;
using Eats.Ingestion.Workday.Application.JobPostDiscovery;
using Eats.Ingestion.Workday.Application.JobPosts;
using Eats.Ingestion.Workday.Application.JobPostSync;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobDetails;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobPosts;
using Eats.Ingestion.Workday.Application.JobSources;
using Eats.Ingestion.Workday.Application.TaskQueue;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday.Mappers;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPostSyncQueue;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Eats.Ingestion.Workday.Configuration;
public static class DependencyInjection
{
    public static IServiceCollection AddWorkdayModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        
        // UPDATE: migrating schema from public to workday for all workday ingestion. Will be adding additional schemas
        // moving forward to align with new module layout in Ingestion service. 
        // https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table#schema-and-table-name
        services.AddDbContext<WorkdayDbContext>(options => options.UseNpgsql(connectionString, x => 
        x.MigrationsHistoryTable("__EFMigrationsHistory", "workday")));
        // Uncomment and run the following line in case a db needs to be migrated before using new schema(s)
        // services.AddDbContext<WorkdayDbContext>(options => options.UseNpgsql(connectionString));
        
        
        services.AddScoped<IJobPostRepository, JobPostRepository>();
        services.AddScoped<IJobSourceRepository, JobSourceRepository>();
                services.AddScoped<ITaskQueue, ITaskQueue.TaskQueue>();
        services.AddSingleton<IJobLinkBuilder, WorkdayJobLinkBuilder>();

        
        services.AddHealthChecks()
            .AddDbContextCheck<WorkdayDbContext>(
                name: "postgresql",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]
            );
        
        services.AddSingleton<IWorkdayParser, IWorkdayParser.WorkdayParser>();
        services.AddScoped<ITaskQueueService, ITaskQueueService.TaskQueueService>();
        services.AddScoped<IJobSourceService, IJobSourceService.JobSourceService>();
        services.AddScoped<IJobPostSyncService, IJobPostSyncService.JobPostSyncService>();
        services.AddScoped<IJobPostService, IJobPostService.JobPostService>();
        services.AddScoped<IJobScreenService, JobScreenService>(sp => new JobScreenService([
            new IJobPostScreener.LocationScreener(),
            new IJobPostScreener.UriPathScreener(),
            new IJobPostScreener.TitleScreener(),    
        ], [
            new IJobDetailScreener.LocationScreener()
        ]));

        services.AddSingleton<IJobPostDiscoveryServiceFactory, IJobPostDiscoveryServiceFactory.JobPostDiscoveryServiceFactory>();


        services.AddWorkdayHttpClientWithRetries();
        return services;
    }


    private static IServiceCollection AddWorkdayHttpClientWithRetries(this IServiceCollection services)
    {
        services.AddHttpClient(nameof(WorkdayJobsGateway), client =>
        {
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");
        })
        .AddResilienceHandler("workday-retry", (builder, context) =>
        {
            var logger = context.ServiceProvider
                .GetRequiredService<ILogger<WorkdayJobsGateway>>();

            builder.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                MaxDelay = TimeSpan.FromSeconds(10),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldRetryAfterHeader = true,
                ShouldHandle = args =>
                {
                    if (args.Outcome.Exception is HttpRequestException)
                        return ValueTask.FromResult(true);

                    if (args.Outcome.Result is { } response)
                    {
                        var retry = response.StatusCode is
                            HttpStatusCode.TooManyRequests or
                            HttpStatusCode.RequestTimeout or
                            HttpStatusCode.BadGateway or
                            HttpStatusCode.ServiceUnavailable or
                            HttpStatusCode.GatewayTimeout;

                        return ValueTask.FromResult(retry);
                    }

                    return ValueTask.FromResult(false);
                },
                OnRetry = args =>
                {
                    logger.LogWarning(
                        "Retrying Workday request. Attempt: {Attempt}, Delay: {Delay}",
                        args.AttemptNumber + 1,
                        args.RetryDelay);

                    return default;
                }
            });
        });
        return services;
    }

}



internal sealed class WorkdaySourceConfiguration
{
    public string? CompanyName { get; init; }
    public string? BaseUrl { get; init; }
}
