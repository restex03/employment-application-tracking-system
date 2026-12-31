using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobDetails;

namespace Eats.Ingestion.Workday.Domain.JobPosts;

public sealed record JobPostDetailDiscovery(
    string Description,
    string? RequisitionId,
    string Title,
    string? RemoteType,
    string? EmploymentType = null,
    JobPostLocation[]? Locations = null,
    DateTime? PostedDate = null,
    string? ValidThrough = null,
    string[]? ApplicantLocations = null,
    DateTime FetchedAt = default) : IJobDetailScreenCriteria;