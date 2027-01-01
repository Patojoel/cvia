using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSearchCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_job_search_tasks_purpose",
                table: "job_search_tasks");

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_search_tasks_purpose",
                table: "job_search_tasks",
                sql: "purpose IN ('elsewhere','rank','complete')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_job_search_tasks_purpose",
                table: "job_search_tasks");

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_search_tasks_purpose",
                table: "job_search_tasks",
                sql: "purpose IN ('elsewhere','rank')");
        }
    }
}