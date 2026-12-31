namespace Eats.Ingestion.Workday.Domain.JobPosts;

public sealed class JobPostLocation
{
    public string? StreetAddress { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? Country { get; init; }
}
