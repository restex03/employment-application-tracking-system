import { Module } from "@nestjs/common";
import { JobAssessmentService } from "../../Application/JobAssessment/JobAssessmentService";
import { IJobAssessmentContext } from "../../Application/JobAssessment/Pipeline/IJobAssessmentContext";
import { CalculateJobMatchScore } from "../../Application/JobAssessment/Pipeline/Steps/CalculateJobMatchScore";
import { ExtractJobRequirements } from "../../Application/JobAssessment/Pipeline/Steps/ExtractJobRequirements";
import { MatchJobRequirements } from "../../Application/JobAssessment/Pipeline/Steps/MatchJobRequirements";
import { ScreenJob } from "../../Application/JobAssessment/Pipeline/Steps/ScreenJob";
import { JobAssessmentQueueService } from "../../Application/JobAssessment/PipelineQueue/JobAssessmentQueueService";
import { JobAssessmentQueueWorkerService } from "../../Application/JobAssessment/PipelineQueue/JobAssessmentQueueWorkerService";
import { IJobAssessmentQueueWorkerService } from "../../Application/JobAssessment/PipelineQueue/IJobAssessmentQueueWorkerService";
import { JobRequirementDirectMatchingService } from "../../Application/JobAssessment/RequirementMatching/DirectMatching/JobRequirementDirectMatchingService";
import { JobRequirementMatchMapper } from "../../Application/JobAssessment/RequirementMatching/Mappers/JobRequirementMatchMapper";
import { JobRequirementsMatchingService } from "../../Application/JobAssessment/RequirementMatching/JobRequirementsMatchingService";
import { JobRequirementTransferableMatchingService } from "../../Application/JobAssessment/RequirementMatching/TransferableMatching/JobRequirementTransferableMatchingService";
import { JobRequirementsExtractionService } from "../../Application/JobAssessment/RequirementsExtraction/JobRequirementsExtractionService";
import { IJobRequirementsExtractionService } from "../../Application/JobAssessment/RequirementsExtraction/IJobRequirementsExtractionService";
import { JobScreeningService } from "../../Application/JobAssessment/Screening/Ollama/JobScreeningService";
import { IJobScreeningService } from "../../Application/JobAssessment/Screening/IJobScreeningService";
import { PipelineRunner } from "../../Application/Pipelines/PipelineRunner";
import { IJobMatchScoreCalculator } from "../../Domain/JobAssessment/Scoring/IJobMatchScoreCalculator";
import { JobMatchScoreCalculator } from "../../Domain/JobAssessment/Scoring/JobMatchScoreCalculator";
import { GenerateStructuredRetryStrategyProvider } from "../../Infrastructure/Inference/OpenAi/InferenceRetries/GenerateStructuredRetryStrategyProvider";
import { LlmTargetRegistry } from "../../Infrastructure/Inference/OpenAi/LlmTargetRegistry/LlmTargetRegistry";
import { OpenAiInferenceProvider } from "../../Infrastructure/Inference/OpenAi/OpenAiInferenceProvider";
import { InfrastructureModule } from "../../Infrastructure/InfrastructureModule";
import { TOKENS } from "../../DependencyInjection/tokens";
import { IJobAssessmentService } from "../../Application/JobAssessment/IJobAssessmentService";
import { IJobRequirementDirectMatchingService } from "../../Application/JobAssessment/RequirementMatching/DirectMatching/IJobRequirementDirectMatchingService";
import { IJobRequirementsMatchingService } from "../../Application/JobAssessment/RequirementMatching/IJobRequirementMatchingService";
import { IJobRequirementTransferableMatchingService } from "../../Application/JobAssessment/RequirementMatching/TransferableMatching/IJobRequirementTransferableMatchingService";
import { ILlmInferenceProvider } from "../../Infrastructure/Inference/ILlmInferenceProvider";
import { ILogger } from "../../Infrastructure/Logging/ILogger";
import { IJobAssessmentQueue } from "../../Infrastructure/Persistence/Queues/JobAssessmentQueue/IJobAssessmentQueue";
import { IJobAssessmentRepository } from "../../Infrastructure/Persistence/JobAssessments/IJobAssessmentRepository";
import { IJobCandidateProfileRepository } from "../../Infrastructure/Persistence/JobCandidateProfiles/IJobCandidateProfileRepository";
import { IJobPostRepository } from "../../Infrastructure/Persistence/JobPost/IJobPostRepository";
import { JobAssessmentsController } from "../Controllers/JobAssessmentsController";
import { QueueJobsController } from "../Controllers/QueueJobsController";

@Module({
    imports: [InfrastructureModule],
    controllers: [JobAssessmentsController, QueueJobsController],
    providers: [
        {
            provide: TOKENS.inferenceProvider,
            inject: [TOKENS.logger],
            useFactory: (logger: ILogger) =>
                new OpenAiInferenceProvider(
                    logger,
                    LlmTargetRegistry.Mistral_Medium_3_5_hosted,
                    new GenerateStructuredRetryStrategyProvider()
                ),
        },
        {
            provide: TOKENS.screeningService,
            inject: [TOKENS.inferenceProvider, TOKENS.logger],
            useFactory: (inference: ILlmInferenceProvider, logger: ILogger): IJobScreeningService =>
                new JobScreeningService(inference, logger),
        },
        {
            provide: TOKENS.requirementsExtractionService,
            inject: [TOKENS.inferenceProvider, TOKENS.logger],
            useFactory: (inference: ILlmInferenceProvider, logger: ILogger): IJobRequirementsExtractionService =>
                new JobRequirementsExtractionService(inference, logger),
        },
        {
            provide: TOKENS.directMatchingService,
            inject: [TOKENS.inferenceProvider, TOKENS.logger],
            useFactory: (inference: ILlmInferenceProvider, logger: ILogger) =>
                new JobRequirementDirectMatchingService(inference, logger),
        },
        {
            provide: TOKENS.transferableMatchingService,
            inject: [TOKENS.inferenceProvider, TOKENS.logger],
            useFactory: (inference: ILlmInferenceProvider, logger: ILogger) =>
                new JobRequirementTransferableMatchingService(inference, logger),
        },
        {
            provide: TOKENS.requirementMatchMapper,
            useClass: JobRequirementMatchMapper,
        },
        {
            provide: TOKENS.requirementsMatchingService,
            inject: [
                TOKENS.directMatchingService,
                TOKENS.transferableMatchingService,
                TOKENS.requirementMatchMapper,
                TOKENS.logger,
            ],
            useFactory: (
                direct: IJobRequirementDirectMatchingService,
                transferable: IJobRequirementTransferableMatchingService,
                mapper: JobRequirementMatchMapper,
                logger: ILogger
            ) => new JobRequirementsMatchingService(direct, transferable, mapper, logger),
        },
        {
            provide: TOKENS.matchScoreCalculator,
            useClass: JobMatchScoreCalculator,
        },
        {
            provide: PipelineRunner<IJobAssessmentContext>,
            inject: [
                TOKENS.screeningService,
                TOKENS.requirementsExtractionService,
                TOKENS.requirementsMatchingService,
                TOKENS.matchScoreCalculator,
            ],
            useFactory: (
                screening: IJobScreeningService,
                extraction: IJobRequirementsExtractionService,
                matching: IJobRequirementsMatchingService,
                scoreCalculator: IJobMatchScoreCalculator
            ) =>
                new PipelineRunner<IJobAssessmentContext>([
                    new ScreenJob(screening),
                    new ExtractJobRequirements(extraction),
                    new MatchJobRequirements(matching),
                    new CalculateJobMatchScore(scoreCalculator),
                ]),
        },
        {
            provide: TOKENS.jobAssessmentService,
            inject: [
                TOKENS.candidateProfileRepository,
                PipelineRunner<IJobAssessmentContext>,
                TOKENS.jobPostRepository,
                TOKENS.jobAssessmentRepository,
                TOKENS.logger,
            ],
            useFactory: (
                profileRepository: IJobCandidateProfileRepository,
                pipeline: PipelineRunner<IJobAssessmentContext>,
                jobPostRepository: IJobPostRepository,
                assessmentRepository: IJobAssessmentRepository,
                logger: ILogger
            ) => new JobAssessmentService(profileRepository, pipeline, jobPostRepository, assessmentRepository, logger),
        },
        {
            provide: TOKENS.jobAssessmentQueueService,
            inject: [TOKENS.jobAssessmentQueue],
            useFactory: (queue: IJobAssessmentQueue) => new JobAssessmentQueueService(queue),
        },
        {
            provide: TOKENS.jobAssessmentQueueWorkerService,
            inject: [TOKENS.jobAssessmentQueue, TOKENS.jobAssessmentService, TOKENS.logger],
            useFactory: (
                queue: IJobAssessmentQueue,
                assessment: IJobAssessmentService,
                logger: ILogger
            ): IJobAssessmentQueueWorkerService => new JobAssessmentQueueWorkerService(queue, assessment, logger),
        },
    ],
    exports: [TOKENS.jobAssessmentService, TOKENS.jobAssessmentQueueService, TOKENS.jobAssessmentQueueWorkerService],
})
export class AssessmentsModule {}
