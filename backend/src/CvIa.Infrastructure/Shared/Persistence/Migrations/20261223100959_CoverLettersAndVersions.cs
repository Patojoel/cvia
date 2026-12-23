using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CoverLettersAndVersions : Migration
    {
        private static readonly string[] UserCvCreated = ["user_id", "tailored_cv_id", "created_at"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cover_letters",
                columns: table => new
                {
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tone = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    body = table.Column<string>(type: "text", maxLength: 5000, nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cover_letters", x => x.tailored_cv_id);
                    table.CheckConstraint("ck_cover_letters_tone", "tone IN ('formal','administrative','modern')");
                    table.ForeignKey(
                        name: "fk_cover_letters_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cover_letters_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cover_letters_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tailored_cv_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document = table.Column<string>(type: "jsonb", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tailored_cv_versions", x => x.id);
                    table.CheckConstraint("ck_tailored_cv_versions_reason", "reason IN ('generated','copied','edited','restored','updated')");
                    table.ForeignKey(
                        name: "fk_tailored_cv_versions_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tailored_cv_versions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cover_letter_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    body = table.Column<string>(type: "text", maxLength: 5000, nullable: false),
                    tone = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cover_letter_versions", x => x.id);
                    table.CheckConstraint("ck_cover_letter_versions_reason", "reason IN ('generated','edited','restored')");
                    table.CheckConstraint("ck_cover_letter_versions_tone", "tone IN ('formal','administrative','modern')");
                    table.ForeignKey(
                        name: "fk_cover_letter_versions_cover_letters_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "cover_letters",
                        principalColumn: "tailored_cv_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cover_letter_versions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cover_letter_versions_cv_created",
                table: "cover_letter_versions",
                columns: UserCvCreated);

            migrationBuilder.CreateIndex(
                name: "ix_cover_letter_versions_tailored_cv_id",
                table: "cover_letter_versions",
                column: "tailored_cv_id");

            migrationBuilder.CreateIndex(
                name: "ix_cover_letters_user",
                table: "cover_letters",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_cover_letters_job",
                table: "cover_letters",
                column: "job_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_versions_cv_created",
                table: "tailored_cv_versions",
                columns: UserCvCreated);

            migrationBuilder.CreateIndex(
                name: "ix_tailored_cv_versions_tailored_cv_id",
                table: "tailored_cv_versions",
                column: "tailored_cv_id");

            // UC-065 : chaque CV adapté déjà prêt reçoit sa première version, celle de sa génération.
            migrationBuilder.Sql("""
                INSERT INTO tailored_cv_versions (id, tailored_cv_id, user_id, document, schema_version, reason, created_at)
                SELECT gen_random_uuid(), c.tailored_cv_id, c.user_id, c.document, c.schema_version, 'generated', t.created_at
                FROM tailored_cv_contents c
                JOIN tailored_cvs t ON t.id = c.tailored_cv_id AND t.user_id = c.user_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cover_letter_versions");

            migrationBuilder.DropTable(
                name: "tailored_cv_versions");

            migrationBuilder.DropTable(
                name: "cover_letters");
        }
    }
}