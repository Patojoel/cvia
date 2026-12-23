using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TailoredCvs : Migration
    {
        private static readonly string[] TailoredCvsUserCreatedColumns = ["user_id", "created_at"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tailored_cvs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "text", maxLength: 60, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cvs", x => x.id);
                    table.ForeignKey(
                        name: "fk_tailored_cvs_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cvs_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cvs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tailored_cv_contents",
                columns: table => new
                {
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document = table.Column<string>(type: "jsonb", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    language = table.Column<string>(type: "text", maxLength: 2, nullable: false),
                    score_before = table.Column<int>(type: "integer", nullable: false),
                    score_after = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cv_contents", x => x.tailored_cv_id);
                    table.CheckConstraint("ck_tailored_cv_contents_language", "language IN ('fr','en')");
                    table.CheckConstraint("ck_tailored_cv_contents_scores", "score_before BETWEEN 0 AND 100 AND score_after BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "fk_tailored_cv_contents_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cv_contents_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_contents_user_id",
                table: "tailored_cv_contents",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cvs_offer",
                table: "tailored_cvs",
                column: "offer_id");

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cvs_user_created",
                table: "tailored_cvs",
                columns: TailoredCvsUserCreatedColumns);

            migrationBuilder.CreateIndex(
                name: "ux_tailored_cvs_job",
                table: "tailored_cvs",
                column: "job_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tailored_cv_contents");

            migrationBuilder.DropTable(
                name: "tailored_cvs");
        }
    }
}