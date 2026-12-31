
using System.Diagnostics;
using System.Net;
using Eats.Ingestion.Host.FeatureFlags;
using Eats.Ingestion.Workday.Application.JobPostDiscovery;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners;
using Eats.Ingestion.Workday.Domain.JobSources;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;
using Microsoft.FeatureManagement;

namespace Eats.Ingestion.Host.Workers;
public sealed class JobDetailHydrator(
    IServiceScopeFactory scopeFactory,
    IFeatureManager featureManager,
    ILogger<JobDetailHydrator> logger
    ) : BackgroundService
{
    private static readonly TimeSpan CoolDownInterval =
        TimeSpan.FromMinutes(15);

    private static readonly TimeSpan PollingInterval = 
        TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ThrottleInterval =
        TimeSpan.FromMilliseconds(500);

    private const int BatchCount = 10;
    private readonly Dictionary<Guid, JobSource> jobSourceCache = [];

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {

        var isEnabled = await featureManager.IsEnabledAsync(FeatureConstants.JobDetailHydrator);
        if (!isEnabled)
        {
            logger.LogInformation("Feature disabled: {Feature}", FeatureConstants.JobDetailHydrator);
            return;
        }

        logger.LogInformation("Feature enabled: {Feature}", FeatureConstants.JobDetailHydrator);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();

                var repository = scope.ServiceProvider
                    .GetRequiredService<IJobPostRepository>();

                var sourceRepository = scope.ServiceProvider
                    .GetRequiredService<IJobSourceRepository>();

                var discoveryFactory = scope.ServiceProvider
                    .GetRequiredService<IJobPostDiscoveryServiceFactory>();

                var jobScreenService = scope.ServiceProvider
                    .GetRequiredService<IJobScreenService>();

                var batch = await repository.GetNextRandomDryBatchAsync(
                    BatchCount, stoppingToken);

                if (batch.Count == 0)
                {
                    logger.LogDebug("No job posts require detail hydration");
                    await ResetAndWait(PollingInterval, stoppingToken);
                    continue;
                }

                // This batch is independent of the source-sync queue, so it has no SyncBatchId.
                using var batchLogScope = logger.BeginScope(new Dictionary<string, object>
                {
                    ["RunId"] = Guid.NewGuid(),
                    ["Pipeline"] = nameof(JobDetailHydrator)
                });

                var stopwatch = Stopwatch.StartNew();
                logger.LogInformation(
                    "Hydrating a batch of {JobPostCount} job posts",
                    batch.Count);

                var failedCount = 0;
                var excludedCount = 0;

                foreach (var jobPost in batch)
                {
                    using var jobLogScope = logger.BeginScope(new Dictionary<string, object>
                    {
                        ["JobPostId"] = jobPost.Id,
                        ["JobSourceId"] = jobPost.SourceId
                    });

                    try
                    {
                        var source = await GetJobSource(jobPost.SourceId, sourceRepository);

                        var discoveryService =
                            discoveryFactory.Create(source);

                        var detail = await discoveryService.FetchDetail(
                            jobPost.DetailPath, stoppingToken);
                        
                        if (jobScreenService.IsSatisfiedBy(detail))
                        {
                            jobPost.HydrateDetail(detail);
                            jobPost.UpdateLocations(detail.Locations);
                            jobPost.Publish();
                        }
                        else
                        {
                            jobPost.Exclude();
                            excludedCount++;
                        }

                        await repository.PersistHydrationAsync(
                            jobPost, stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (HttpRequestException ex)
                        when (ex.StatusCode == HttpStatusCode.Forbidden)
                    {
                        // 403 from Workday means the job is no longer available (filled, expired, or removed).
                        // Mark as excluded so it won't be retried.
                        jobPost.Exclude();
                        excludedCount++;
                        await repository.PersistHydrationAsync(jobPost, stoppingToken);

                        logger.LogInformation(
                            "Job post {JobPostId} is no longer available at source (HTTP 403); excluded from hydration",
                            jobPost.Id);
                    }
                    catch (Exception ex)
                    {
                        failedCount++;

                        logger.LogError(
                            ex,
                            "Failed to hydrate job post {JobPostId}",
                            jobPost.Id);
                    }

                    await Task.Delay(
                        ThrottleInterval, stoppingToken);
                }

                stopwatch.Stop();
                logger.LogInformation(
                    "Completed job-post detail hydration batch in {DurationMs}ms: [{SucceededCount} succeeded | {FailedCount} failed | {ExcludedCount} excluded]",
                    stopwatch.ElapsedMilliseconds,
                    batch.Count - failedCount - excludedCount,
                    failedCount,
                    excludedCount);

                // Cooldown period in case the entire batch fails
                if (failedCount == batch.Count)
                {
                    logger.LogWarning(
                        "All {JobPostCount} job posts in the hydration batch failed; pausing before retry",
                        batch.Count);
                    await ResetAndWait(CoolDownInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "JobPost detail hydrator iteration failed");

                try
                {
                    await ResetAndWait(CoolDownInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        logger.LogInformation("JobPost detail hydrator stopped");
    }

    private async Task ResetAndWait(TimeSpan delay, CancellationToken stoppingToken)
    {
        jobSourceCache.Clear();
        await Task.Delay(delay, stoppingToken);

    }

    private async Task<JobSource> GetJobSource(Guid sourceId, IJobSourceRepository sourceRepository)
    {
        if (jobSourceCache.TryGetValue(sourceId, out var cachedSource))
        {
            return cachedSource;
        }

        var source = await sourceRepository.GetByIdOrThrowAsync(sourceId);
        jobSourceCache.Add(sourceId, source);
        return source;
    }
}
