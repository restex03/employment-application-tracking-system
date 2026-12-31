namespace Eats.Ingestion.Workday.Infrastructure.JobSources.Workday;

public interface IJobLinkBuilder
{
    Uri BuildJobLink(Uri detailBaseUrl, string detailPath);
}
