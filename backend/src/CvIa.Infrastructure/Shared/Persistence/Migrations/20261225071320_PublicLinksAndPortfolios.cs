using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PublicLinksAndPortfolios : Migration
    {
        private static readonly string[] ProjectPosition = ["project_id", "position"];
        private static readonly string[] UserPosition = ["user_id", "position"];
        private static readonly string[] Page = ["user_id", "kind", "tailored_cv_id"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "portfolios",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    intro = table.Column<string>(type: "text", maxLength: 600, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolios", x => x.user_id);
                    table.CheckConstraint("ck_portfolios_template", "template IN ('developer', 'designer', 'communication', 'architecture', 'photo_video', 'general')");
                    table.ForeignKey(
                        name: "fk_portfolios_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "project_descriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "text", maxLength: 1200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_descriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_project_descriptions_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_project_descriptions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "public_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token = table.Column<string>(type: "text", maxLength: 22, nullable: false),
                    kind = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: true),
                    shows_phone = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_public_links", x => x.id);
                    table.CheckConstraint("ck_public_links_kind", "kind IN ('cv', 'portfolio')");
                    table.CheckConstraint("ck_public_links_page", "kind = 'cv' OR tailored_cv_id IS NULL");
                    table.ForeignKey(
                        name: "fk_public_links_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_public_links_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_projects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "text", maxLength: 100, nullable: false),
                    role = table.Column<string>(type: "text", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", maxLength: 1200, nullable: false),
                    links = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolio_projects", x => x.id);
                    table.ForeignKey(
                        name: "fk_portfolio_projects_portfolios_user_id",
                        column: x => x.user_id,
                        principalTable: "portfolios",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_images",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolio_images", x => x.id);
                    table.ForeignKey(
                        name: "fk_portfolio_images_portfolio_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "portfolio_projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_portfolio_images_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_images_project_position",
                table: "portfolio_images",
                columns: ProjectPosition);

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_images_user",
                table: "portfolio_images",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_projects_user_position",
                table: "portfolio_projects",
                columns: UserPosition);

            migrationBuilder.CreateIndex(
                name: "ix_project_descriptions_user",
                table: "project_descriptions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_project_descriptions_job",
                table: "project_descriptions",
                column: "job_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_public_links_tailored_cv",
                table: "public_links",
                column: "tailored_cv_id");

            migrationBuilder.CreateIndex(
                name: "ux_public_links_page",
                table: "public_links",
                columns: Page,
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ux_public_links_token",
                table: "public_links",
                column: "token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "portfolio_images");

            migrationBuilder.DropTable(
                name: "project_descriptions");

            migrationBuilder.DropTable(
                name: "public_links");

            migrationBuilder.DropTable(
                name: "portfolio_projects");

            migrationBuilder.DropTable(
                name: "portfolios");
        }
    }
}