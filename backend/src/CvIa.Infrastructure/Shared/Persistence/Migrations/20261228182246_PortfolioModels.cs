using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PortfolioModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolio_styles_font",
                table: "portfolio_styles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolio_styles_palette",
                table: "portfolio_styles");

            // Chaque modèle a maintenant sa propre écriture : le choix enregistré ne sert plus.
            migrationBuilder.DropColumn(
                name: "font",
                table: "portfolio_styles");

            // UC-118 R6 : les anciens modèles et leurs couleurs deviennent les plus proches des nouveaux, avant les nouvelles contraintes.
            migrationBuilder.Sql("""
                UPDATE portfolios SET template = CASE template
                    WHEN 'atelier' THEN 'kiosque'
                    WHEN 'grille' THEN 'mosaique'
                    WHEN 'console' THEN 'fil'
                    WHEN 'chantier' THEN 'sommaire'
                    WHEN 'revue' THEN 'sommaire'
                    WHEN 'pellicule' THEN 'studio'
                    ELSE 'mosaique'
                END;
                """);
            migrationBuilder.Sql("""
                UPDATE portfolio_styles SET palette = CASE palette
                    WHEN 'terre' THEN 'soleil'
                    WHEN 'chantier' THEN 'soleil'
                    WHEN 'encre' THEN 'craie'
                    WHEN 'bissap' THEN 'hibiscus'
                    ELSE palette
                END;
                """);

            migrationBuilder.AddColumn<int>(
                name: "height",
                table: "portfolio_images",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "width",
                table: "portfolio_images",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // UC-118 R4 : la taille des images déjà là, lue dans l'en-tête WebP écrit par le serveur (VP8, VP8L ou VP8X).
            migrationBuilder.Sql("""
                UPDATE portfolio_images SET
                    width = CASE substring(content FROM 13 FOR 4)
                        WHEN '\x56503820' THEN (get_byte(content, 26) + get_byte(content, 27) * 256) & 16383
                        WHEN '\x5650384c' THEN ((get_byte(content, 21) + get_byte(content, 22) * 256) & 16383) + 1
                        WHEN '\x56503858' THEN get_byte(content, 24) + get_byte(content, 25) * 256 + get_byte(content, 26) * 65536 + 1
                        ELSE 0 END,
                    height = CASE substring(content FROM 13 FOR 4)
                        WHEN '\x56503820' THEN (get_byte(content, 28) + get_byte(content, 29) * 256) & 16383
                        WHEN '\x5650384c' THEN
                            (((get_byte(content, 22) + get_byte(content, 23) * 256 + get_byte(content, 24) * 65536) >> 6) & 16383) + 1
                        WHEN '\x56503858' THEN get_byte(content, 27) + get_byte(content, 28) * 256 + get_byte(content, 29) * 65536 + 1
                        ELSE 0 END
                WHERE octet_length(content) >= 30;
                """);
            // Une image illisible n'empêche pas la mise à jour : elle garde un format courant.
            migrationBuilder.Sql("UPDATE portfolio_images SET width = 1600, height = 1200 WHERE width = 0 OR height = 0;");
            migrationBuilder.Sql("ALTER TABLE portfolio_images ALTER COLUMN width DROP DEFAULT, ALTER COLUMN height DROP DEFAULT;");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios",
                sql: "template IN ('kiosque', 'mosaique', 'defile', 'sommaire', 'studio', 'fil')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolio_styles_palette",
                table: "portfolio_styles",
                sql: "palette IN ('soleil', 'lagune', 'hibiscus', 'craie', 'nuit', 'foret')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolio_images_dimensions",
                table: "portfolio_images",
                sql: "width > 0 AND height > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolio_styles_palette",
                table: "portfolio_styles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_portfolio_images_dimensions",
                table: "portfolio_images");

            migrationBuilder.DropColumn(
                name: "height",
                table: "portfolio_images");

            migrationBuilder.DropColumn(
                name: "width",
                table: "portfolio_images");

            // Deux anciens modèles et deux anciennes couleurs se confondent à la montée : le retour prend le plus proche.
            migrationBuilder.Sql("""
                UPDATE portfolios SET template = CASE template
                    WHEN 'kiosque' THEN 'atelier'
                    WHEN 'fil' THEN 'console'
                    WHEN 'sommaire' THEN 'revue'
                    WHEN 'studio' THEN 'pellicule'
                    WHEN 'defile' THEN 'pellicule'
                    ELSE 'grille'
                END;
                """);
            migrationBuilder.Sql("""
                UPDATE portfolio_styles SET palette = CASE palette
                    WHEN 'soleil' THEN 'terre'
                    WHEN 'craie' THEN 'encre'
                    WHEN 'hibiscus' THEN 'bissap'
                    WHEN 'foret' THEN 'lagune'
                    ELSE palette
                END;
                """);

            migrationBuilder.AddColumn<string>(
                name: "font",
                table: "portfolio_styles",
                type: "text",
                maxLength: 20,
                nullable: false,
                defaultValue: "nette");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolios_template",
                table: "portfolios",
                sql: "template IN ('atelier', 'grille', 'console', 'chantier', 'pellicule', 'revue')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolio_styles_font",
                table: "portfolio_styles",
                sql: "font IN ('nette', 'affiche', 'revue', 'ronde')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_portfolio_styles_palette",
                table: "portfolio_styles",
                sql: "palette IN ('terre', 'encre', 'lagune', 'chantier', 'nuit', 'bissap')");
        }
    }
}