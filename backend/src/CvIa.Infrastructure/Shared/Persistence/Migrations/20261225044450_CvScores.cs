using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CvScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "demands",
                table: "offer_comparisons",
                newName: "score");

            // UC-094 : l'ancien contenu (les demandes seules) n'a ni niveau ni preuve : la comparaison se refait, les réponses restent.
            migrationBuilder.Sql("UPDATE offer_comparisons SET score = NULL, source_hash = '';");

            migrationBuilder.AlterColumn<int>(
                name: "score_before",
                table: "tailored_cv_contents",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "score_after",
                table: "tailored_cv_contents",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            // Les anciens scores comptaient des mots : ils se recalculent à l'ouverture du CV.
            migrationBuilder.Sql("UPDATE tailored_cv_contents SET score_before = NULL, score_after = NULL;");

            migrationBuilder.CreateTable(
                name: "global_cv_scores",
                columns: table => new
                {
                    global_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    result = table.Column<string>(type: "jsonb", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_global_cv_scores", x => x.global_cv_id);
                    table.ForeignKey(
                        name: "fk_global_cv_scores_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_global_cv_scores_global_cvs_global_cv_id",
                        column: x => x.global_cv_id,
                        principalTable: "global_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_global_cv_scores_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "offer_grids",
                columns: table => new
                {
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sheet_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    grid = table.Column<string>(type: "jsonb", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_offer_grids", x => x.offer_id);
                    table.ForeignKey(
                        name: "fk_offer_grids_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_offer_grids_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tailored_cv_scores",
                columns: table => new
                {
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    result = table.Column<string>(type: "jsonb", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cv_scores", x => x.tailored_cv_id);
                    table.ForeignKey(
                        name: "fk_tailored_cv_scores_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_tailored_cv_scores_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cv_scores_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_global_cv_scores_user",
                table: "global_cv_scores",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_global_cv_scores_job",
                table: "global_cv_scores",
                column: "job_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_offer_grids_user",
                table: "offer_grids",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_scores_user",
                table: "tailored_cv_scores",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_tailored_cv_scores_job",
                table: "tailored_cv_scores",
                column: "job_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "global_cv_scores");

            migrationBuilder.DropTable(
                name: "offer_grids");

            migrationBuilder.DropTable(
                name: "tailored_cv_scores");

            migrationBuilder.RenameColumn(
                name: "score",
                table: "offer_comparisons",
                newName: "demands");

            migrationBuilder.Sql("UPDATE offer_comparisons SET demands = NULL, source_hash = '';");

            migrationBuilder.AlterColumn<int>(
                name: "score_before",
                table: "tailored_cv_contents",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "score_after",
                table: "tailored_cv_contents",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}