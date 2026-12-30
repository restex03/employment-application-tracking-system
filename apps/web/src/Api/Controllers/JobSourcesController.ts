import { Controller, Get, Inject, NotFoundException, Param, Query } from "@nestjs/common";
import { z } from "zod";
import { IJobSourceGateway } from "../../Infrastructure/JobSourcing/IJobSourceGateway";
import { ILogger } from "../../Infrastructure/Logging/ILogger";
import { TOKENS } from "../../DependencyInjection/tokens";
import { jobSourceQuerySchema } from "../Schemas/ApiRouteSchemas";
import { throwInternalError } from "./controller-errors";

@Controller("job-sources")
export class JobSourcesController {
    constructor(
        @Inject(TOKENS.jobSourceGateway) private readonly jobSources: IJobSourceGateway,
        @Inject(TOKENS.logger) private readonly logger: ILogger
    ) {}

    @Get()
    async getAll(@Query({ schema: jobSourceQuerySchema }) query: z.infer<typeof jobSourceQuerySchema>) {
        const context = "[GET] /api/v1/job-sources";
        this.logger.info(context);
        try {
            return query.companyName
                ? await this.jobSources.getAllByCompanyName(query.companyName)
                : await this.jobSources.getAll();
        } catch (error) {
            return throwInternalError(this.logger, context, "Failed to retrieve job sources", error);
        }
    }
}
