namespace Eats.Ingestion.Workday.Application.JobPostSync.Models;

public sealed record SyncBatchSummaryDto(
    Guid SyncBatchId,
    int TotalCount,
    int QueuedCount,
    int InProgressCount,
    int CompletedCount,
    int FailedCount);
