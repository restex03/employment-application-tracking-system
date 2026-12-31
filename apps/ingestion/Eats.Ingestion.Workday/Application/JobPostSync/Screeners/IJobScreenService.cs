using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobDetails;
using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobPosts;

namespace Eats.Ingestion.Workday.Application.JobPostSync.Screeners;

public interface IJobScreenService
{
    bool IsSatisfiedBy(IJobPostScreenCriteria jobPost);

    bool IsSatisfiedBy(IJobDetailScreenCriteria jobDetail);
}