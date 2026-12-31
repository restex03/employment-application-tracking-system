using Eats.Ingestion.Workday.Application.TaskQueue;

namespace Eats.Ingestion.Workday.Application.JobPostSync.Models;

public sealed record JobPostSyncEnqueueResponse(
    Guid SyncBatchId,
    IReadOnlyList<JobPostSyncQueueTask> QueueTasks);