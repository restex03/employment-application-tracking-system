using Eats.Ingestion.Workday.Domain.JobPosts;
using Eats.Ingestion.Workday.Domain.JobSources;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday.Mappers;
using JobPostDiscoveryModel = Eats.Ingestion.Workday.Application.JobPostDiscovery.Models.JobPostDiscovery;
using IJobPostDiscoveryService = Eats.Ingestion.Workday.Application.JobPostDiscovery.IJobPostDiscoveryService;
using Microsoft.Extensions.Logging;

namespace Eats.Ingestion.Workday.Infrastructure.JobSources.Workday;

public sealed class WorkdayJobDiscoveryService(
    JobSource jobSource,
    WorkdayJobsGateway gateway,
    WorkdayJobPostMapper jobPostMapper,
    WorkdayJobDetailMapper jobDetailMapper,
    ILogger<WorkdayJobDiscoveryService> logger) : IJobPostDiscoveryService
{
    private const int PageSize = 20;

    public async Task<IReadOnlyList<JobPostDiscoveryModel>> FetchList(
        string? searchText,
        CancellationToken cancellationToken)
    {
        var baseUri = GetBaseUri(jobSource.BaseUrl);
        var discovered = new Dictionary<string, JobPostDiscoveryModel>(StringComparer.Ordinal);
        var offset = 0;
        int? total = null;

        do
        {
            var response = await gateway.Search(baseUri, PageSize, offset, searchText, cancellationToken);
            total ??= response.Total;
            foreach (var posting in response.JobPostings)
            {
                var mapped = jobPostMapper.Map(jobSource, posting);
                if (mapped is not null)
                {
                    discovered[mapped.DetailPath] = mapped;
                }
            }

            logger.LogTrace(
                "Fetched {Count} Workday job postings for {JobSource} at offset {Offset}",
                response.JobPostings.Count,
                jobSource.CompanyName,
                offset);
            offset += PageSize;
        } while (offset < total);

        return discovered.Values.ToArray();
    }

    public async Task<JobPostDetailDiscovery> FetchDetail(
            string detailPath,
        CancellationToken cancellationToken = default)
    {
        var response = await gateway.GetDetail(GetBaseUri(jobSource.BaseUrl), detailPath, cancellationToken);
        return jobDetailMapper.Map(response);
    }

    private static Uri GetBaseUri(string baseUrl)
    {
        return new Uri(baseUrl.EndsWith("/", StringComparison.Ordinal) ? baseUrl : $"{baseUrl}/");
    }
}