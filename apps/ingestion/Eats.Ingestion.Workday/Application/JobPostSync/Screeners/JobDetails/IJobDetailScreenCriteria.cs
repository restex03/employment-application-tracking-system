using Eats.Ingestion.Workday.Domain.JobPosts;
namespace Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobDetails;
public interface IJobDetailScreenCriteria
{
    public JobPostLocation[]? Locations { get; }
}