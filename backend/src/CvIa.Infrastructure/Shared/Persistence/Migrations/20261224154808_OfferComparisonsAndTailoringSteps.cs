using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OfferComparisonsAndTailoringSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "offer_comparisons",
                columns: table => new
                {
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    demands = table.Column<string>(type: "jsonb", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_offer_comparisons", x => x.offer_id);
                    table.ForeignKey(
                        name: "fk_offer_comparisons_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_offer_comparisons_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_offer_comparisons_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tailored_cv_completed_steps",
                columns: table => new
                {
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", maxLength: 12, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cv_completed_steps", x => new { x.tailored_cv_id, x.step });
                    table.CheckConstraint("ck_tailored_cv_completed_steps_step", "step IN ('profile','experiences','skills')");
                    table.ForeignKey(
                        name: "fk_tailored_cv_completed_steps_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cv_completed_steps_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tailored_cv_sources",
                columns: table => new
                {
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document = table.Column<string>(type: "jsonb", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    changes = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cv_sources", x => x.tailored_cv_id);
                    table.ForeignKey(
                        name: "fk_tailored_cv_sources_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cv_sources_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "offer_answers",
                columns: table => new
                {
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    demand = table.Column<string>(type: "text", maxLength: 60, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    level = table.Column<string>(type: "text", maxLength: 5, nullable: false),
                    place = table.Column<string>(type: "text", maxLength: 120, nullable: false),
                    statement = table.Column<string>(type: "text", maxLength: 120, nullable: false),
                    answered_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_offer_answers", x => new { x.offer_id, x.demand });
                    table.CheckConstraint("ck_offer_answers_level", "level IN ('often','some','never')");
                    table.ForeignKey(
                        name: "fk_offer_answers_offer_comparisons_offer_id",
                        column: x => x.offer_id,
                        principalTable: "offer_comparisons",
                        principalColumn: "offer_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_offer_answers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_offer_answers_user",
                table: "offer_answers",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_offer_comparisons_user",
                table: "offer_comparisons",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_offer_comparisons_job",
                table: "offer_comparisons",
                column: "job_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_completed_steps_user",
                table: "tailored_cv_completed_steps",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_sources_user",
                table: "tailored_cv_sources",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "offer_answers");

            migrationBuilder.DropTable(
                name: "tailored_cv_completed_steps");

            migrationBuilder.DropTable(
                name: "tailored_cv_sources");

            migrationBuilder.DropTable(
                name: "offer_comparisons");
        }
    }
}