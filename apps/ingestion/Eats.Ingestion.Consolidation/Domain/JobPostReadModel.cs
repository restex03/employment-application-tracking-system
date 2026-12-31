internal sealed class JobPostReadModel
{
    public Guid Id { get; init; }
    public Guid SourceId { get; init; }
    public string Provider { get; init; } = null!;
    public string CompanyName { get; init; } = null!;
    public string Title { get; init; } = null!;
    public DateTime? PublishedDate { get; init; }
}