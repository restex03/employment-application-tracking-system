using Eats.Ingestion.Workday.Application.JobPostSync.Screeners.JobPosts;

namespace Eats.Ingestion.Workday.Application.JobPostDiscovery.Models;

public sealed record JobPostDiscovery(
    Guid SourceId,
    string Title,
    string DetailPath,
    Uri JobLink,
    string? RequisitionId,
    string? Location,
    DateTime? PostedDate, 
    string? RemoteType) : IJobPostScreenCriteria;