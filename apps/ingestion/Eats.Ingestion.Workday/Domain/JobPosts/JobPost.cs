using Eats.Ingestion.Workday.Infrastructure.JobSources.Workday;

namespace Eats.Ingestion.Workday.Domain.JobPosts;

public sealed class JobPost
{
    private JobPost()
    {
    }

    public JobPost(
        Guid id,
        Guid sourceId,
        string title,
        string detailPath,
        DateTime ingestionDate,
        Uri jobLink,
        string? requisitionId = null,
        string[]? locations = null,
        DateTime? postedDate = null,
        JobPostDetailDiscovery? detail = null,
        string? remoteType = null)
    {
        Id = id;
        SourceId = sourceId;
        RequisitionId = requisitionId;
        Title = title;
        DetailPath = detailPath;
        Locations = locations ?? [];
        PostedDate = postedDate;
        IngestionDate = ingestionDate;
        RemoteType = remoteType;
        JobLink = jobLink ?? throw new ArgumentNullException(nameof(jobLink));
        if (detail is not null)
        {
            HydrateDetail(detail);
        }
    }

    public Guid Id { get; private set; }
    public Guid SourceId { get; private set; }
    public string? RequisitionId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string DetailPath { get; private set; } = string.Empty;
    public string[] Locations { get; private set; } = [];
    public DateTime IngestionDate { get; private set; }
    public JobPostDetail? Detail { get; private set; }
    public string? RemoteType { get; private set; }
    public Uri JobLink { get; private set; } = null!;
    public DateTime? PostedDate { get; private set; }
    public bool ExcludeFromPublication { get; private set; }

    public DateTime? PublishedDate { get; private set; }

    public void HydrateDetail(JobPostDetailDiscovery detail)
    {
        ArgumentNullException.ThrowIfNull(detail);


        Detail = new JobPostDetail(
            Id,
            detail.Description,
            detail.EmploymentType,
            detail.Locations,
            detail.ValidThrough,
            detail.RemoteType,
            detail.ApplicantLocations,
            detail.FetchedAt);
        RequisitionId = detail.RequisitionId ?? RequisitionId;
        RemoteType = detail.RemoteType ?? RemoteType;
        PostedDate = detail.PostedDate ?? PostedDate;
        // TODO: Update Locations to include location details from the job post detail if available
    }

    public void UpdateLocations(JobPostLocation[]? locations)
    {
        if (locations is null || locations.Length == 0)
        {
            return;
        }

        var cities = locations
            .Select(x => x.City)
            .OfType<string>()
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToArray();

        var countries = locations
            .Select(x => x.Country)
            .OfType<string>()
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToArray();

            var currentLocations = Locations ?? [];
            var combined = currentLocations
                .Concat(cities)
                .Concat(countries)
                .Distinct()
                .OrderBy(x => x)
                .ToArray();
        Locations = combined;

    }

    public void Exclude()
    {
        PublishedDate = null;
        ExcludeFromPublication = true;
    }

    public void Publish()
    {
        if (ExcludeFromPublication) 
        {
            throw new InvalidOperationException("Cannot mark a job post as ready for publication if it is excluded.");
        }

        PublishedDate = DateTime.UtcNow;
    }
}
