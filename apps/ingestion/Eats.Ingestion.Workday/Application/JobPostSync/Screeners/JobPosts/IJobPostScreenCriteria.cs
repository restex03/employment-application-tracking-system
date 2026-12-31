using Eats.Ingestion.Workday.Domain.JobPosts;

namespace Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobPosts;
public interface IJobPostScreenCriteria
{
    public string? Location { get; }
    public string Title { get; }

    public string DetailPath { get; }

}