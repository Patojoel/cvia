using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSourceTrials : Migration
    {
        // Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
        private static readonly string[] PromptColumns = ["prompt", "activated_at", "active_version", "version"];
        private static readonly string[] PriceColumns =
            ["id", "input_usd_micros_per_mtok", "model", "output_usd_micros_per_mtok", "valid_from"];
        private static readonly string[] TrialsOfSource = ["source_id", "requested_at"];
        private static readonly bool[] NewestFirst = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls");

            migrationBuilder.CreateTable(
                name: "job_source_trials",
                columns: table => new
                {
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    preview = table.Column<string>(type: "jsonb", nullable: true),
                    read_count = table.Column<short>(type: "smallint", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_trials", x => x.job_id);
                    table.ForeignKey(
                        name: "fk_job_source_trials_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_source_trials_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "active_prompt_versions",
                columns: PromptColumns,
                values: new object[] { "posting-reader", new DateTimeOffset(new DateTime(2026, 12, 31, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "posting-reader/v1", 0 });

            migrationBuilder.InsertData(
                table: "ai_model_prices",
                columns: PriceColumns,
                values: new object[,]
                {
                    { new Guid("0193d5a0-0000-7000-8000-0000000a1001"), 300000L, "gemini-3.5-flash-lite", 2500000L, new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("0193d5a0-0000-7000-8000-0000000a1002"), 500000L, "gemini-3.1-flash-image", 60000000L, new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.CreateIndex(
                name: "ix_ai_calls_job",
                table: "ai_calls",
                column: "job_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls",
                sql: "action IN ('cv.rewrite','cv.transcribe','cv.read','cv.compose','cv.improve','cv.job_choices','cv.offer_grid','cv.offer_judge','cv.review','cv.rank_offers','cv.tailor_profile','cv.tailor_experiences','cv.tailor_skills','cv.tailor_check','cv.translate','cv.letter','cv.message','portfolio.describe','offer.read','photo.retouch','posting.read')");

            migrationBuilder.CreateIndex(
                name: "ix_job_source_trials_source",
                table: "job_source_trials",
                columns: TrialsOfSource,
                descending: NewestFirst);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_source_trials");

            migrationBuilder.DropIndex(
                name: "ix_ai_calls_job",
                table: "ai_calls");

            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls");

            migrationBuilder.DeleteData(
                table: "active_prompt_versions",
                keyColumn: "prompt",
                keyValue: "posting-reader");

            migrationBuilder.DeleteData(
                table: "ai_model_prices",
                keyColumn: "id",
                keyValue: new Guid("0193d5a0-0000-7000-8000-0000000a1001"));

            migrationBuilder.DeleteData(
                table: "ai_model_prices",
                keyColumn: "id",
                keyValue: new Guid("0193d5a0-0000-7000-8000-0000000a1002"));

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls",
                sql: "action IN ('cv.rewrite','cv.transcribe','cv.read','cv.compose','cv.improve','cv.job_choices','cv.offer_grid','cv.offer_judge','cv.review','cv.rank_offers','cv.tailor_profile','cv.tailor_experiences','cv.tailor_skills','cv.tailor_check','cv.translate','cv.letter','cv.message','portfolio.describe','offer.read','photo.retouch')");
        }
    }
}