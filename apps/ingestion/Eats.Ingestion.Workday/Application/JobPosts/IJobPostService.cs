using Eats.Ingestion.Workday.Application.JobPosts.Models;
using Eats.Ingestion.Workday.Domain.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;

namespace Eats.Ingestion.Workday.Application.JobPosts;

public interface IJobPostService
{
    Task AddMany(IEnumerable<JobPost> jobPosts, CancellationToken cancellationToken = default);
    Task Update(JobPost jobPost, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobPostDto>> GetFromDateAsync(JobPostSyncQuery query, CancellationToken ct);

    public class JobPostService(
        IJobPostRepository jobPostRepository,
        IJobSourceRepository jobSourceRepository)
    : IJobPostService
    {
        public Task AddMany(IEnumerable<JobPost> jobPosts, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return jobPostRepository.UpsertManyAsync(jobPosts, cancellationToken);
        }

        public Task Update(JobPost jobPost, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return jobPostRepository.UpsertAsync(jobPost, cancellationToken);
        }

        private async Task<IReadOnlyList<JobPostDto>> MapToViewModels(
            IReadOnlyList<JobPost> jobPosts,
            CancellationToken cancellationToken)
        {
            if (jobPosts.Count == 0)
            {
                return [];
            }

            var sources = await jobSourceRepository.GetRangeAsync(
                jobPosts.Select(jobPost => jobPost.SourceId).Distinct().ToArray(),
                cancellationToken);
            var companyNamesBySourceId = sources.ToDictionary(source => source.Id, source => source.CompanyName);

            return jobPosts.Select(jobPost =>
            {
                if (!companyNamesBySourceId.TryGetValue(jobPost.SourceId, out var companyName))
                {
                    throw new InvalidOperationException($"Job source '{jobPost.SourceId}' was not found.");
                }

                return MapToViewModel(jobPost, companyName);
            }).ToArray();
        }

        private JobPostDto MapToViewModel(JobPost jobPost, string companyName)
        {
            return new JobPostDto
            {
                Id = jobPost.Id,
                SourceId = jobPost.SourceId,
                CompanyName = companyName,
                RequisitionId = jobPost.RequisitionId,
                Title = jobPost.Title,
                JobLink = jobPost.JobLink.AbsoluteUri,
                DetailPath = jobPost.DetailPath,
                Locations = jobPost.Locations,
                PostedDate = jobPost.PostedDate,
                PublishedDate = (DateTime)jobPost.PublishedDate!,
                Detail = MapToDto(jobPost.Detail),
                RemoteType = jobPost.RemoteType,
            };
        }

        private static JobPostDetailDto? MapToDto(JobPostDetail? detail)
        {
            if (detail is null)
            {
                return null;
            }

            return new JobPostDetailDto
            {
                Id = detail.Id,
                Description = detail.Description,
                EmploymentType = detail.EmploymentType,
                Locations = detail.Locations?.Select(location => new JobPostLocationDto
                {
                    StreetAddress = location.StreetAddress,
                    City = location.City,
                    State = location.State,
                    PostalCode = location.PostalCode,
                    Country = location.Country
                }).ToArray(),
                ValidThrough = detail.ValidThrough,
                RemoteType = detail.RemoteType,
                ApplicantLocations = detail.ApplicantLocations,
                FetchedAt = detail.IngestionDate
            };
        }

        public async Task<IReadOnlyList<JobPostDto>> GetFromDateAsync(JobPostSyncQuery query, CancellationToken ct)
        {
            var result = await jobPostRepository.ListAsync(query, ct);
            return await MapToViewModels(result, ct);
        }
    }
}