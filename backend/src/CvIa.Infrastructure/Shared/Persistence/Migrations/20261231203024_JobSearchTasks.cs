using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Code généré par EF : une migration ne s'exécute qu'une fois

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSearchTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "job_id",
                table: "job_searches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "job_search_tasks",
                columns: table => new
                {
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_search_tasks", x => x.job_id);
                    table.CheckConstraint("ck_job_search_tasks_purpose", "purpose IN ('elsewhere','rank')");
                    table.ForeignKey(
                        name: "fk_job_search_tasks_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_search_tasks_job_searches_search_id",
                        column: x => x.search_id,
                        principalTable: "job_searches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_search_tasks_purpose_requested",
                table: "job_search_tasks",
                columns: new[] { "purpose", "requested_at" });

            migrationBuilder.CreateIndex(
                name: "ix_job_search_tasks_search_id",
                table: "job_search_tasks",
                column: "search_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_search_tasks_user_search",
                table: "job_search_tasks",
                columns: new[] { "user_id", "search_id" });

            // Les recherches d'avant cherchaient toutes chez le fournisseur : leur tâche passe dans la nouvelle table.
            migrationBuilder.Sql("""
                INSERT INTO job_search_tasks (job_id, user_id, search_id, purpose, requested_at)
                SELECT job_id, user_id, id, 'elsewhere', requested_at FROM job_searches;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_search_tasks");

            migrationBuilder.AlterColumn<Guid>(
                name: "job_id",
                table: "job_searches",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}