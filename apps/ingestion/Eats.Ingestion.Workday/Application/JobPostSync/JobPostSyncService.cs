using System.Diagnostics;
using Eats.Ingestion.Workday.Application.JobPostDiscovery;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners;
using Eats.Ingestion.Workday.Domain.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;
using Microsoft.Extensions.Logging;
using JobPostDiscoveryModel = Eats.Ingestion.Workday.Application.JobPostDiscovery.Models.JobPostDiscovery;

namespace Eats.Ingestion.Workday.Application.JobPostSync;

public interface IJobPostSyncService
{
       Task SyncJobPostsOrThrowAsync(Guid sourceId, string? searchText = null, CancellationToken cancellationToken = default);

     public class JobPostSyncService(
            IJobSourceRepository jobSourceRepository,
            IJobPostRepository jobPostRepository,
            IJobPostDiscoveryServiceFactory discoveryServiceFactory,
            IJobScreenService screenService,
            ILogger<JobPostSyncService> logger) 
        : IJobPostSyncService
     {


        public async Task SyncJobPostsOrThrowAsync(
            Guid sourceId,
            string? searchText = null,
            CancellationToken ct = default)
        {

            var source = await jobSourceRepository.GetByIdOrThrowAsync(sourceId, ct);

            // Correlation (SyncBatchId, QueueTaskId, RunId) is inherited from the
            // ambient scope created by JobSynchronizer; only source-level context is added here.
            using var scope = logger.BeginScope(
                new Dictionary<string, object>
                {
                    ["JobSourceId"] = sourceId,
                    ["JobSource"] = source.CompanyName
                });

            logger.LogInformation("Syncing job posts from source {JobSource}", source.CompanyName);
            var stopwatch = Stopwatch.StartNew();
            var discoveryService = discoveryServiceFactory.Create(source);
            var discoveredJobs = await discoveryService.FetchList(searchText, ct);
            var jobPosts = discoveredJobs
                .Where(screenService.IsSatisfiedBy)
                .Select(CreateJobPost)
                .ToArray();

            await jobPostRepository.UpsertManyAsync(jobPosts, ct);
            stopwatch.Stop();

            logger.LogInformation(
                "Synchronized job posts from {JobSource}: fetched {FetchedCount}, accepted {AcceptedCount} in {DurationMs}ms",
                source.CompanyName,
                discoveredJobs.Count,
                jobPosts.Length,
                stopwatch.ElapsedMilliseconds);
        }


        private static JobPost CreateJobPost(JobPostDiscoveryModel discovery)
        {
            return new JobPost(
                Guid.NewGuid(),
                discovery.SourceId,
                discovery.Title,
                discovery.DetailPath,
                DateTime.UtcNow,
                discovery.JobLink,
                discovery.RequisitionId,
                string.IsNullOrWhiteSpace(discovery.Location) ? [] : [discovery.Location],
                postedDate: discovery.PostedDate,
                remoteType: discovery.RemoteType);
        }
     }
}