using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AiCallsAndPromptVersions : Migration
    {
        private static readonly string[] PromptColumns = ["prompt", "activated_at", "active_version", "version"];

        private static readonly string[] PriceColumns =
            ["id", "input_usd_micros_per_mtok", "model", "output_usd_micros_per_mtok", "valid_from"];

        private static readonly string[] PriceKey = ["model", "valid_from"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "active_prompt_versions",
                columns: table => new
                {
                    prompt = table.Column<string>(type: "text", nullable: false),
                    active_version = table.Column<string>(type: "text", maxLength: 60, nullable: false),
                    activated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_active_prompt_versions", x => x.prompt);
                });

            migrationBuilder.CreateTable(
                name: "ai_calls",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    country_code = table.Column<string>(type: "char(2)", nullable: true),
                    ui_language = table.Column<string>(type: "text", maxLength: 2, nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    called_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ai_calls", x => x.id);
                    table.CheckConstraint("ck_ai_calls_action", "action IN ('cv.rewrite','cv.transcribe','cv.read','cv.compose','cv.improve','cv.job_choices','cv.offer_grid','cv.offer_judge','cv.review','cv.rank_offers','cv.tailor_profile','cv.tailor_experiences','cv.tailor_skills','cv.tailor_check','cv.translate','cv.letter','cv.message','portfolio.describe','offer.read','photo.retouch')");
                    table.CheckConstraint("ck_ai_calls_ui_language", "ui_language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_ai_calls_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ai_model_prices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    input_usd_micros_per_mtok = table.Column<long>(type: "bigint", nullable: false),
                    output_usd_micros_per_mtok = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ai_model_prices", x => x.id);
                    table.CheckConstraint("ck_ai_model_prices_amounts", "input_usd_micros_per_mtok >= 0 AND output_usd_micros_per_mtok >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ai_call_results",
                columns: table => new
                {
                    call_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    prompt_version = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    input_tokens = table.Column<int>(type: "integer", nullable: true),
                    output_tokens = table.Column<int>(type: "integer", nullable: true),
                    cost_usd_micros = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ai_call_results", x => x.call_id);
                    table.CheckConstraint("ck_ai_call_results_cost", "cost_usd_micros IS NULL OR cost_usd_micros >= 0");
                    table.CheckConstraint("ck_ai_call_results_outcome", "outcome IN ('succeeded','output_rejected','fabrication_rejected','provider_failed')");
                    table.ForeignKey(
                        name: "fk_ai_call_results_ai_calls_call_id",
                        column: x => x.call_id,
                        principalTable: "ai_calls",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "active_prompt_versions",
                columns: PromptColumns,
                values: new object[,]
                {
                    { "cv-assistant", new DateTimeOffset(new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "cv-assistant/v8", 0 },
                    { "job-offer-reader", new DateTimeOffset(new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "job-offer-reader/v2", 0 },
                    { "photo-retouch", new DateTimeOffset(new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "photo-retouch/v1", 0 }
                });

            migrationBuilder.InsertData(
                table: "ai_model_prices",
                columns: PriceColumns,
                values: new object[] { new Guid("0193d5a0-0000-7000-8000-0000000a1000"), 100000L, "scripted", 400000L, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.CreateIndex(
                name: "ix_ai_calls_called_at",
                table: "ai_calls",
                column: "called_at");

            migrationBuilder.CreateIndex(
                name: "ix_ai_calls_user",
                table: "ai_calls",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_ai_model_prices_model_from",
                table: "ai_model_prices",
                columns: PriceKey,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "active_prompt_versions");

            migrationBuilder.DropTable(
                name: "ai_call_results");

            migrationBuilder.DropTable(
                name: "ai_model_prices");

            migrationBuilder.DropTable(
                name: "ai_calls");
        }
    }
}