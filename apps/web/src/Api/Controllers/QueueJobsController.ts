import { Body, Controller, Get, HttpCode, HttpStatus, Inject, NotFoundException, Param, Post } from "@nestjs/common";
import { z } from "zod";
import { NotFoundError } from "../../Application/Common/Errors/NotFoundError";
import { IJobAssessmentQueueService } from "../../Application/JobAssessment/PipelineQueue/IJobAssessmentQueueService";
import { IJobPostSyncTaskRequest } from "../../Application/JobPostSync/Queue/IJobPostSyncJob";
import { IIngestionServiceGateway } from "../../Infrastructure/Ingestion/IIngestionServiceGateway";
import { ILogger } from "../../Infrastructure/Logging/ILogger";
import { TOKENS } from "../../DependencyInjection/tokens";
import {
    assessmentJobParamsSchema,
    jobAssessmentEnqueueBodySchema,
    jobPostSyncBodySchema,
} from "../Schemas/ApiRouteSchemas";
import { throwInternalError } from "./controller-errors";

@Controller("queue-jobs")
export class QueueJobsController {
    constructor(
        @Inject(TOKENS.jobAssessmentQueueService) private readonly assessmentQueue: IJobAssessmentQueueService,
        @Inject(TOKENS.ingestionGateway) private readonly ingestion: IIngestionServiceGateway,
        @Inject(TOKENS.logger) private readonly logger: ILogger
    ) {}

    @Post("assessments")
    @HttpCode(HttpStatus.ACCEPTED)
    async enqueueAssessment(
        @Body({ schema: jobAssessmentEnqueueBodySchema }) body: z.infer<typeof jobAssessmentEnqueueBodySchema>
    ) {
        const context = "[POST] /api/v1/queue-jobs/assessments";
        this.logger.info(context);
        try {
            const jobId = await this.assessmentQueue.enqueue(body);
            return { jobId };
        } catch (error) {
            return throwInternalError(this.logger, context, "Failed to enqueue job assessment", error);
        }
    }

    @Get("assessments")
    async getActiveAssessments() {
        const context = "[GET] /api/v1/queue-jobs/assessments";
        this.logger.info(context);
        try {
            return { jobs: await this.assessmentQueue.getActiveJobs() };
        } catch (error) {
            return throwInternalError(this.logger, context, "Failed to get job assessments", error);
        }
    }

    @Get("assessments/:queueJobId")
    async getAssessment(
        @Param({ schema: assessmentJobParamsSchema }) params: z.infer<typeof assessmentJobParamsSchema>
    ) {
        const context = `[GET] /api/v1/queue-jobs/assessments/${params.queueJobId}`;
        this.logger.info(context);
        try {
            return await this.assessmentQueue.getJobByIdOrThrow(params.queueJobId);
        } catch (error) {
            if (error instanceof NotFoundError || (error instanceof Error && error.message.includes("not found"))) {
                this.logger.warn(`${context} Job not found: ${error instanceof Error ? error.message : String(error)}`);
                throw new NotFoundException({ error: "Job not found." });
            }

            return throwInternalError(this.logger, context, "Failed to get job status", error);
        }
    }

    @Post("job-post-syncs")
    @HttpCode(HttpStatus.ACCEPTED)
    async enqueueSync(@Body({ schema: jobPostSyncBodySchema }) body: z.infer<typeof jobPostSyncBodySchema>) {
        const context = "[POST] /api/v1/queue-jobs/job-post-syncs";
        this.logger.info(context);
        const sync: IJobPostSyncTaskRequest = { sourceIds: body.sourceIds, searchText: body.searchText };
        try {
            const syncBatchId = await this.ingestion.initiateJobPostSyncTask(sync);
            this.logger.info(`${context} Sync added to queue successfully`);
            return { syncBatchId };
        } catch (error) {
            if (error instanceof Error && error.message.startsWith("Job source not found:")) {
                this.logger.warn(`${context} ${error.message}`);
                throw new NotFoundException({ message: error.message });
            }

            return throwInternalError(this.logger, context, "Failed to sync job posts", error);
        }
    }

    @Get("job-post-syncs")
    async listActiveSyncs() {
        const context = "[GET] /api/v1/queue-jobs/job-post-syncs";
        this.logger.info(context);
        try {
            return await this.ingestion.getActiveSyncTasks();
        } catch (error) {
            return throwInternalError(this.logger, context, "Failed to get job post sync jobs", error);
        }
    }
}
