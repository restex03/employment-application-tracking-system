using Eats.Ingestion.Workday.Domain.JobPosts;
using JobPostDiscoveryModel = Eats.Ingestion.Workday.Application.JobPostDiscovery.Models.JobPostDiscovery;

namespace Eats.Ingestion.Workday.Application.JobPostDiscovery;

public interface IJobPostDiscoveryService
{
    Task<IReadOnlyList<JobPostDiscoveryModel>> FetchList(
        string? searchText = null,
        CancellationToken cancellationToken = default);

    Task<JobPostDetailDiscovery> FetchDetail(
        string detailPath,
        CancellationToken cancellationToken = default);
}