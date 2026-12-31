using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eats.Ingestion.Workday.Migrations
{
    public partial class MoveTablesToWorkdaySchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema("workday");

            migrationBuilder.RenameTable(
                name: "QueueTasks",
                schema: "public",
                newSchema: "workday");

            migrationBuilder.RenameTable(
                name: "JobSources",
                schema: "public",
                newSchema: "workday");

            migrationBuilder.RenameTable(
                name: "JobPosts",
                schema: "public",
                newSchema: "workday");

            migrationBuilder.RenameTable(
                name: "JobPostDetails",
                schema: "public",
                newSchema: "workday");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "JobPostDetails",
                schema: "workday",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "JobPosts",
                schema: "workday",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "JobSources",
                schema: "workday",
                newSchema: "public");

            migrationBuilder.RenameTable(
                name: "QueueTasks",
                schema: "workday",
                newSchema: "public");
        }
    }
}