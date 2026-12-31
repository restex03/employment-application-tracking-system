namespace Eats.Ingestion.Workday.Application.JobPostSync.Models;
public sealed class QueueTaskDto
{
    public required Guid Id { get; init; }
    public required Guid SyncBatchId { get; init; }
    public required Guid JobSourceId { get; init; }
    public required QueueTaskStatus Status { get; init; }
    public string? Error { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

