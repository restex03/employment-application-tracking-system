import { Controller, Get, Inject } from "@nestjs/common";
import { SqliteDatabaseProvider } from "../../Infrastructure/Persistence/SqliteDatabaseProvider";

enum HealthStatus {
    HEALTHY = "HEALTHY",
    UNHEALTHY = "UNHEALTHY"
}

type HealthResponse = {
    status: HealthStatus,
    error?: string
}
@Controller()
export class HealthController {
    constructor(
        @Inject(SqliteDatabaseProvider) private readonly dbProvider: SqliteDatabaseProvider) { }

    @Get("health/live")
    getHealthLive(): HealthResponse {
        return { status: HealthStatus.HEALTHY };
    }
    @Get("health/ready")
    getHealthReady(): HealthResponse {
        if (!this.dbProvider.client.open) {
            return { status: HealthStatus.UNHEALTHY, error: "Database connection is closed"}
        }

        try {
            this.dbProvider.client.prepare("SELECT 1").get();
            return { status: HealthStatus.HEALTHY }
        } catch (error) {
            const errorMessage = error instanceof Error ? error.message : String(error);
            return { status: HealthStatus.UNHEALTHY, error: errorMessage }
        }
    }
}
