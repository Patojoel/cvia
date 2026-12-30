using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PortfolioSites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_public_links_kind",
                table: "public_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_public_links_page",
                table: "public_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios");

            // UC-110 : le portfolio a son site ; les liens publics ne montrent plus que des CV.
            migrationBuilder.Sql("DELETE FROM public_links WHERE kind = 'portfolio';");
            // L'annonce « portfolio.deleted » n'a plus ni type ni abonné.
            migrationBuilder.Sql("DELETE FROM outbox_messages WHERE type = 'portfolio.deleted' AND processed_at IS NULL;");

            // UC-109 R8 : les anciens modèles deviennent les nouveaux, avant la nouvelle contrainte.
            migrationBuilder.Sql("""
                UPDATE portfolios SET template = CASE template
                    WHEN 'general' THEN 'atelier'
                    WHEN 'designer' THEN 'grille'
                    WHEN 'developer' THEN 'console'
                    WHEN 'architecture' THEN 'chantier'
                    WHEN 'photo_video' THEN 'pellicule'
                    WHEN 'communication' THEN 'revue'
                    ELSE 'atelier'
                END;
                """);

            migrationBuilder.AddColumn<string>(
                name: "headline",
                table: "portfolios",
                type: "text",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "portfolio_project_facts",
                columns: table => new
                {
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    place = table.Column<string>(type: "text", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolio_project_facts", x => x.project_id);
                    table.ForeignKey(
                        name: "fk_portfolio_project_facts_portfolio_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "portfolio_projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_portfolio_project_facts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_sites",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    address = table.Column<string>(type: "text", maxLength: 40, nullable: false),
                    shows_phone = table.Column<bool>(type: "boolean", nullable: false),
                    is_listed = table.Column<bool>(type: "boolean", nullable: false),
                    published_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolio_sites", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_portfolio_sites_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_styles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    palette = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    font = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    hidden_sections = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolio_styles", x => x.user_id);
                    table.CheckConstraint("ck_portfolio_styles_font", "font IN ('nette', 'affiche', 'revue', 'ronde')");
                    table.CheckConstraint("ck_portfolio_styles_palette", "palette IN ('terre', 'encre', 'lagune', 'chantier', 'nuit', 'bissap')");
                    table.ForeignKey(
                        name: "fk_portfolio_styles_portfolios_user_id",
                        column: x => x.user_id,
                        principalTable: "portfolios",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Un portfolio déjà là garde son allure : il compte comme enregistré, avec la couleur et l'écriture de départ de son modèle.
            migrationBuilder.Sql("""
                INSERT INTO portfolio_styles (user_id, palette, font, hidden_sections)
                SELECT user_id,
                    CASE template WHEN 'grille' THEN 'encre' WHEN 'console' THEN 'lagune' WHEN 'chantier' THEN 'chantier'
                        WHEN 'pellicule' THEN 'nuit' WHEN 'revue' THEN 'bissap' ELSE 'terre' END,
                    CASE template WHEN 'grille' THEN 'affiche' WHEN 'console' THEN 'nette' WHEN 'chantier' THEN 'affiche'
                        WHEN 'pellicule' THEN 'nette' WHEN 'revue' THEN 'revue' ELSE 'ronde' END,
                    '{}'
                FROM portfolios;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "ck_public_links_kind",
                table: "public_links",
                sql: "kind IN ('cv')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios",
                sql: "template IN ('atelier', 'grille', 'console', 'chantier', 'pellicule', 'revue')");

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_project_facts_user",
                table: "portfolio_project_facts",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_portfolio_sites_address",
                table: "portfolio_sites",
                column: "address",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "portfolio_project_facts");

            migrationBuilder.DropTable(
                name: "portfolio_sites");

            migrationBuilder.DropTable(
                name: "portfolio_styles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_public_links_kind",
                table: "public_links");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios");

            // Les liens de portfolio supprimés à la montée ne reviennent pas ; adresses, styles, années et lieux sont perdus.
            migrationBuilder.Sql("""
                UPDATE portfolios SET template = CASE template
                    WHEN 'grille' THEN 'designer'
                    WHEN 'console' THEN 'developer'
                    WHEN 'chantier' THEN 'architecture'
                    WHEN 'pellicule' THEN 'photo_video'
                    WHEN 'revue' THEN 'communication'
                    ELSE 'general'
                END;
                """);

            migrationBuilder.DropColumn(
                name: "headline",
                table: "portfolios");

            migrationBuilder.AddCheckConstraint(
                name: "ck_public_links_kind",
                table: "public_links",
                sql: "kind IN ('cv', 'portfolio')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_public_links_page",
                table: "public_links",
                sql: "kind = 'cv' OR tailored_cv_id IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios",
                sql: "template IN ('developer', 'designer', 'communication', 'architecture', 'photo_video', 'general')");
        }
    }
}