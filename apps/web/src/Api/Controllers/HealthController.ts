import { Controller, Get } from "@nestjs/common";
import { SqliteDatabaseProvider } from "../../Infrastructure/Persistence/SqliteDatabaseProvider";

@Controller()
export class HealthController {

    constructor(private readonly dbProvider: SqliteDatabaseProvider) { }
    @Get("health/live")
    getHealthLive(): { status: string } {
        return { status: "ok" };
    }
    @Get("health/ready")
    getHealthReady(): { status: string } {
        // todo: update to check db
        return { status: "ok" };
    }
}
