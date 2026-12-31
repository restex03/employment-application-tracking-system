using Eats.Ingestion.Workday.Infrastructure.Persistence.JobSources;

namespace Eats.Ingestion.Workday.Application.JobSources;

public interface IJobSourceService
{
    Task<IReadOnlyList<JobSourceDto>> GetAll(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobSourceDto>> GetByCompanyName(string companyName, CancellationToken cancellationToken = default);

    // TODO: Add upsert operations


    public class JobSourceService : IJobSourceService
    {
        public JobSourceService(IJobSourceRepository jobSourceRepository)
        {
            _jobSourceRepository = jobSourceRepository;
        }

        private readonly IJobSourceRepository _jobSourceRepository;

        public async Task<IReadOnlyList<JobSourceDto>> GetAll(CancellationToken cancellationToken = default)
        {
            var result = await _jobSourceRepository.GetAllAsync(cancellationToken);
            return result.Select(source => new JobSourceDto
            {
                Id = source.Id,
                CompanyName = source.CompanyName,
                BaseUrl = source.BaseUrl,
                BrowserBaseUrl = source.BrowserBaseUrl
            }).ToList();
        }

        public async Task<IReadOnlyList<JobSourceDto>> GetByCompanyName(string companyName, CancellationToken cancellationToken = default)
        {
            var result = await _jobSourceRepository.GetByCompanyNameAsync(companyName, cancellationToken);
            return result.Select(source => new JobSourceDto
            {
                Id = source.Id,
                CompanyName = source.CompanyName,
                BaseUrl = source.BaseUrl,
                BrowserBaseUrl = source.BrowserBaseUrl
            }).ToList();
        }
    }
}

public class JobSourceDto
{
    public required Guid Id { get; init; }
    public required string CompanyName { get; init; }
    public required string BaseUrl { get; init; }
    public required string BrowserBaseUrl { get; init; }

}