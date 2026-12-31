namespace Eats.Ingestion.Consolidation.Domain;
internal sealed class PublishedJobPost
{
    public Guid Id { get; init; }
    public Guid SourceId { get; init; }
    public string Provider { get; init; } = null!;
    public string CompanyName { get; init; } = null!;
    public string? RequisitionId { get; init; }
    public string Title { get; init; } = null!;
    public string JobLink { get; init; } = null!;
    public string DetailPath { get; init; } = null!;
    public string[] Locations { get; init; } = [];
    public DateTime? PostedDate { get; init; }
    public DateTime PublishedDate { get; init; }
    public string? RemoteType { get; init; }

    // Job detail properties
    public Guid? DetailId { get; init; }
    public string? Description { get; init; }
    public string? EmploymentType { get; init; }
    public string? DetailLocations { get; init; }
    public string? ValidThrough { get; init; }
    public string? DetailRemoteType { get; init; }
    public string? ApplicantLocations { get; init; }
    public DateTime? DetailFetchedAt { get; init; }
}