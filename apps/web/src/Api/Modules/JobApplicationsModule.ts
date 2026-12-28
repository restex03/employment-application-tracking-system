import { Module } from "@nestjs/common";
import { JobApplicationService } from "../../Application/JobApplications/JobApplicationService";
import { ILogger } from "../../Infrastructure/Logging/ILogger";
import { IFileSystemRepository } from "../../Infrastructure/Persistence/FileSystem/IFileSystemRepository";
import { IJobApplicationRepository } from "../../Infrastructure/Persistence/JobApplications/IJobApplicationRepository";
import { InfrastructureModule } from "../../Infrastructure/InfrastructureModule";
import { TOKENS } from "../../DependencyInjection/tokens";
import { AttachmentsController } from "../Controllers/AttachmentsController";
import { JobApplicationsController } from "../Controllers/JobApplicationsController";

@Module({
    imports: [InfrastructureModule],
    controllers: [AttachmentsController, JobApplicationsController],
    providers: [
        {
            provide: TOKENS.jobApplicationService,
            inject: [TOKENS.jobApplicationRepository, TOKENS.fileSystemRepository, TOKENS.logger],
            useFactory: (repository: IJobApplicationRepository, fileSystem: IFileSystemRepository, logger: ILogger) =>
                new JobApplicationService(repository, fileSystem, logger),
        },
    ],
    exports: [TOKENS.jobApplicationService],
})
export class JobApplicationsModule {}
