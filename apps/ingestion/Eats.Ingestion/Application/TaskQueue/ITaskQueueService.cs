using Eats.Ingestion.Application.JobPostDiscovery;
using Eats.Ingestion.Application.JobPostSync.Queue;
using Eats.Ingestion.Domain.JobPosts;
using Eats.Ingestion.Domain.JobSources;
using Eats.Ingestion.Infrastructure.Persistence.JobPosts;
using Eats.Ingestion.Infrastructure.Persistence.JobPostSyncQueue;
using Eats.Ingestion.Infrastructure.Persistence.JobSources;

namespace Eats.Ingestion.Application.JobPostSync;

public interface ITaskQueueService
{
    Task<QueueTaskDto> GetByIdOrThrowAsync(Guid id, CancellationToken cancellationToken = default);
    Task<JobPostSyncEnqueueResponse> AddAsync(JobPostSyncTask task, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QueueTaskDto>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QueueTaskDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QueueTaskDto>> GetByBatchIdAsync(Guid syncBatchId, CancellationToken cancellationToken = default);
    Task<SyncBatchSummaryDto?> GetBatchSummaryAsync(Guid syncBatchId, CancellationToken cancellationToken = default);

    public sealed class TaskQueueService(
        ITaskQueue taskQueue,
        IJobSourceRepository sourceRepository,
        ILogger<TaskQueueService> logger) 
    : ITaskQueueService
    {

        public async Task<QueueTaskDto> GetByIdOrThrowAsync(Guid id, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting queue task by id {QueueTaskId}", id);
            var qt = await taskQueue.GetTaskByIdOrThrowAsync(id, cancellationToken);
            var result = MapToViewModel(qt);
            return result;
        }

        public async Task<IReadOnlyList<QueueTaskDto>> GetAllActiveAsync(CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting all active queue tasks");
            var result = await taskQueue.GetAllActive(cancellationToken);
            return result.Select(MapToViewModel).ToList();
        }

        public async Task<IReadOnlyList<QueueTaskDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting all queue tasks");
            var result = await taskQueue.GetAllAsync(cancellationToken);
            return result.Select(MapToViewModel).ToList();
        }

        public async Task<JobPostSyncEnqueueResponse> AddAsync(JobPostSyncTask task, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Adding a new queue task with search text {SearchText} and source ids {JobSourceIds}", task.SearchText, task.SourceIds);
            var syncBatchId = Guid.NewGuid();
            var queueTasks = new List<JobPostSyncQueueTask>();
            var sourceIds = task.SourceIds.Any()
            ?  task.SourceIds
            : (await sourceRepository.GetAllAsync(cancellationToken)).Select(s => s.Id);
            foreach (var sourceId in sourceIds)
            {
                var jobId = await taskQueue.Enqueue(
                    syncBatchId: syncBatchId,
                    sourceId,
                    task.SearchText,
                    cancellationToken);
                queueTasks.Add(new JobPostSyncQueueTask { SourceId = sourceId, JobId = jobId });
            }
            logger.LogInformation("Enqueued {EnqueuedCount} job-post sync tasks in batch {SyncBatchId}", queueTasks.Count, syncBatchId);
            return new JobPostSyncEnqueueResponse(syncBatchId, queueTasks);
        }

        public async Task<IReadOnlyList<QueueTaskDto>> GetByBatchIdAsync(
            Guid syncBatchId, CancellationToken cancellationToken = default)
        {
            var tasks = await taskQueue.GetByBatchIdAsync(syncBatchId, cancellationToken);
            return tasks.Select(MapToViewModel).ToArray();
        }

        public async Task<SyncBatchSummaryDto?> GetBatchSummaryAsync(
            Guid syncBatchId, CancellationToken cancellationToken = default)
        {
            var summary = await taskQueue.GetBatchSummaryAsync(syncBatchId, cancellationToken);
            return summary is null ? null : new SyncBatchSummaryDto(
                summary.SyncBatchId,
                summary.TotalCount,
                summary.QueuedCount,
                summary.InProgressCount,
                summary.CompletedCount,
                summary.FailedCount);
        }

        private static QueueTaskDto MapToViewModel(QueueTask task)
        {
            var status = task.Status switch
            {
                QueueTaskStatusDomain.Queued => QueueTaskStatus.Queued,
                QueueTaskStatusDomain.InProgress => QueueTaskStatus.InProgress,
                QueueTaskStatusDomain.Completed => QueueTaskStatus.Completed,
                QueueTaskStatusDomain.Failed => QueueTaskStatus.Failed,
                _ => throw new InvalidOperationException($"Unknown status: {task.Status}")
            };
            return new QueueTaskDto
            {
                Id = task.Id,
                SyncBatchId = task.SyncBatchId,
                JobSourceId = task.SourceId,
                Status = status,
                Error = task.Error,
                CreatedAt = task.CreatedAt,
                CompletedAt = task.CompletedAt
            };
        }
    }
}

public class JobPostSyncQueueTask
{
    public required Guid SourceId { get; init; }
    public required Guid JobId { get; init; }
}