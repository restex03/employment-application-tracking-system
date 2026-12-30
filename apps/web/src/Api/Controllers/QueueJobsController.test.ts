import { Module, RequestMethod, StandardSchemaValidationPipe } from "@nestjs/common";
import { NestFactory } from "@nestjs/core";
import { FastifyAdapter, NestFastifyApplication } from "@nestjs/platform-fastify";
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from "vitest";
import { IJobAssessmentQueueService } from "../../Application/JobAssessment/PipelineQueue/IJobAssessmentQueueService";
import { IIngestionServiceGateway } from "../../Infrastructure/Ingestion/IIngestionServiceGateway";
import { ILogger } from "../../Infrastructure/Logging/ILogger";
import { TOKENS } from "../../DependencyInjection/tokens";
import { QueueJobsController } from "./QueueJobsController";
import { IJobPost } from "../../Domain/JobPosts/IJobPost";

const assessmentQueue: IJobAssessmentQueueService = {
    getActiveJobs: vi.fn().mockResolvedValue([]),
    enqueue: vi.fn().mockResolvedValue("queue-job-1"),
    getJobByIdOrThrow: vi.fn(),
};
const ingestion: IIngestionServiceGateway = {
    getQueueTaskById: vi.fn(),
    getActiveSyncTasks: vi.fn().mockResolvedValue([]),
    initiateJobPostSyncTask: vi.fn(),
    listPublishedJobsFromDate: vi.fn(),
};
const logger: ILogger = {
    trace: vi.fn(),
    debug: vi.fn(),
    info: vi.fn(),
    warn: vi.fn(),
    error: vi.fn(),
};

@Module({
    controllers: [QueueJobsController],
    providers: [
        { provide: TOKENS.jobAssessmentQueueService, useValue: assessmentQueue },
        { provide: TOKENS.ingestionGateway, useValue: ingestion },
        { provide: TOKENS.logger, useValue: logger },
    ],
})
class QueueJobsTestModule {}

describe("QueueJobsController", () => {
    let app: NestFastifyApplication;

    beforeAll(async () => {
        app = await NestFactory.create<NestFastifyApplication>(
            QueueJobsTestModule,
            new FastifyAdapter({ logger: false }),
            { logger: false }
        );
        app.setGlobalPrefix("api/v1", {
            exclude: [{ path: "health", method: RequestMethod.ALL }],
        });
        app.useGlobalPipes(new StandardSchemaValidationPipe());
        await app.init();
    });

    afterAll(async () => {
        await app.close();
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it("enqueues an assessment job from the request body", async () => {
        const response = await app.inject({
            method: "POST",
            url: "/api/v1/queue-jobs/assessments",
            payload: { jobPostId: "post-1", candidateProfileId: "profile-1" },
        });

        expect(response.statusCode).toBe(202);
        expect(response.json()).toEqual({ jobId: "queue-job-1" });
        expect(assessmentQueue.enqueue).toHaveBeenCalledWith({
            jobPostId: "post-1",
            candidateProfileId: "profile-1",
        });
    });

    it("rejects an invalid enqueue body", async () => {
        const response = await app.inject({
            method: "POST",
            url: "/api/v1/queue-jobs/assessments",
            payload: { jobPostId: "", candidateProfileId: "profile-1" },
        });

        expect(response.statusCode).toBe(400);
        expect(assessmentQueue.enqueue).not.toHaveBeenCalled();
    });

    it("enqueues a job post sync from the request body", async () => {
        vi.mocked(ingestion.initiateJobPostSyncTask).mockResolvedValue("sync-batch-1");

        const response = await app.inject({
            method: "POST",
            url: "/api/v1/queue-jobs/job-post-syncs",
            payload: { sourceIds: ["source-1", "source-2"], searchText: "software engineer" },
        });

        expect(response.statusCode).toBe(202);
        expect(response.json()).toEqual({ syncBatchId: "sync-batch-1" });
        expect(ingestion.initiateJobPostSyncTask).toHaveBeenCalledWith({
            sourceIds: ["source-1", "source-2"],
            searchText: "software engineer",
        });
    });

    it("lists active job post syncs", async () => {
        const activeSyncs = [
            { id: "sync-1", sourceIds: ["source-1"], status: "running" },
            { id: "sync-2", sourceIds: ["source-2"], status: "queued" },
        ];
        vi.mocked(ingestion.getActiveSyncTasks).mockResolvedValue(activeSyncs);

        const response = await app.inject({
            method: "GET",
            url: "/api/v1/queue-jobs/job-post-syncs",
        });

        expect(response.statusCode).toBe(200);
        expect(response.json()).toEqual(activeSyncs);
    });
});
