using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSearches : Migration
    {
        private static readonly string[] SearchPosition = ["search_id", "position"];
        private static readonly string[] UserRequested = ["user_id", "requested_at"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_job_offers_source",
                table: "job_offers");

            migrationBuilder.CreateTable(
                name: "job_searches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    query = table.Column<string>(type: "jsonb", nullable: false),
                    query_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_searches", x => x.id);
                    table.ForeignKey(
                        name: "fk_job_searches_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_searches_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_search_results",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    posting = table.Column<string>(type: "jsonb", nullable: false),
                    level = table.Column<string>(type: "text", maxLength: 10, nullable: true),
                    reason = table.Column<string>(type: "text", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_search_results", x => x.id);
                    table.CheckConstraint("ck_job_search_results_level", "level IN ('very_close','close','far')");
                    table.ForeignKey(
                        name: "fk_job_search_results_job_searches_search_id",
                        column: x => x.search_id,
                        principalTable: "job_searches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_search_results_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_offers_source",
                table: "job_offers",
                sql: "source IN ('text','image','link','search')");

            migrationBuilder.CreateIndex(
                name: "ix_job_search_results_user_id",
                table: "job_search_results",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_job_search_results_search_position",
                table: "job_search_results",
                columns: SearchPosition,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_job_searches_requested",
                table: "job_searches",
                column: "requested_at");

            migrationBuilder.CreateIndex(
                name: "ix_job_searches_user_requested",
                table: "job_searches",
                columns: UserRequested);

            migrationBuilder.CreateIndex(
                name: "ux_job_searches_job",
                table: "job_searches",
                column: "job_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_search_results");

            migrationBuilder.DropTable(
                name: "job_searches");

            migrationBuilder.DropCheckConstraint(
                name: "ck_job_offers_source",
                table: "job_offers");

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_offers_source",
                table: "job_offers",
                sql: "source IN ('text','image','link')");
        }
    }
}