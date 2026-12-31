using Eats.Ingestion.Workday.Domain.JobSources;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday;
using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday.Mappers;
using Microsoft.Extensions.Logging;

namespace Eats.Ingestion.Workday.Application.JobPostDiscovery;

public interface IJobPostDiscoveryServiceFactory
{
    IJobPostDiscoveryService Create(JobSource source);


    public sealed class JobPostDiscoveryServiceFactory(
    IHttpClientFactory httpClientFactory,
    ILoggerFactory loggerFactory,
    IJobLinkBuilder jobLinkBuilder,
    IWorkdayParser workdayParser) : IJobPostDiscoveryServiceFactory
{
    public IJobPostDiscoveryService Create(JobSource source)
    {
        return new WorkdayJobDiscoveryService(
            source,
            new WorkdayJobsGateway(
                httpClientFactory.CreateClient(nameof(WorkdayJobsGateway)),
                loggerFactory.CreateLogger<WorkdayJobsGateway>()),
            new WorkdayJobPostMapper(
                loggerFactory.CreateLogger<WorkdayJobPostMapper>(),
                jobLinkBuilder,
                workdayParser),
            new WorkdayJobDetailMapper(),
            loggerFactory.CreateLogger<WorkdayJobDiscoveryService>());
    }
}
}