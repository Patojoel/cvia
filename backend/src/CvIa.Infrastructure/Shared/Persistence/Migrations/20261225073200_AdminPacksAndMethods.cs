using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminPacksAndMethods : Migration
    {
        private static readonly string[] CountryThenId = ["country_code", "id"];
        private static readonly string[] CountryCodePosition = ["country_code", "position"];
        private static readonly string[] CountryCodeFeaturedPackId = ["country_code", "featured_pack_id"];
        private static readonly string[] CountryCodeCode = ["country_code", "code"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_credit_packs_country_code",
                table: "credit_packs");

            migrationBuilder.DropIndex(
                name: "ux_credit_packs_country_position",
                table: "credit_packs");

            migrationBuilder.DropIndex(
                name: "ux_credit_packs_featured",
                table: "credit_packs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_packs_code",
                table: "credit_packs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_packs_credits",
                table: "credit_packs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_billing_countries_welcome_bonus_credits",
                table: "billing_countries");

            migrationBuilder.AddColumn<bool>(
                name: "is_open",
                table: "payment_methods",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "featured_pack_id",
                table: "billing_countries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "billing_countries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "ak_credit_packs_country_code_id",
                table: "credit_packs",
                columns: CountryThenId);

            migrationBuilder.CreateTable(
                name: "credit_pack_names",
                columns: table => new
                {
                    pack_id = table.Column<Guid>(type: "uuid", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_pack_names", x => new { x.pack_id, x.language });
                    table.CheckConstraint("ck_credit_pack_names_language", "language IN ('fr','en')");
                    table.CheckConstraint("ck_credit_pack_names_name", "char_length(name) BETWEEN 1 AND 40");
                    table.ForeignKey(
                        name: "fk_credit_pack_names_credit_packs_pack_id",
                        column: x => x.pack_id,
                        principalTable: "credit_packs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddColumn<bool>(
                name: "is_on_sale",
                table: "credit_packs",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Données à copier avant de supprimer les colonnes : voir AdminPacksAndMethodsSql.
            migrationBuilder.Sql(AdminPacksAndMethodsSql.CopyPackSettings);

            migrationBuilder.DropColumn(
                name: "code",
                table: "credit_packs");

            migrationBuilder.DropColumn(
                name: "is_featured",
                table: "credit_packs");

            migrationBuilder.CreateIndex(
                name: "ix_credit_packs_country_position",
                table: "credit_packs",
                columns: CountryCodePosition);

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_packs_credits",
                table: "credit_packs",
                sql: "credits BETWEEN 1 AND 1000");

            migrationBuilder.CreateIndex(
                name: "ix_billing_countries_country_code_featured_pack_id",
                table: "billing_countries",
                columns: CountryCodeFeaturedPackId);

            migrationBuilder.AddCheckConstraint(
                name: "ck_billing_countries_welcome_bonus_credits",
                table: "billing_countries",
                sql: "welcome_bonus_credits BETWEEN 0 AND 20");

            migrationBuilder.AddForeignKey(
                name: "fk_billing_countries_credit_packs_country_code_featured_pack_id",
                table: "billing_countries",
                columns: CountryCodeFeaturedPackId,
                principalTable: "credit_packs",
                principalColumns: CountryThenId,
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "credit_packs",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_featured",
                table: "credit_packs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Avant de supprimer les noms et le pack mis en avant : voir AdminPacksAndMethodsSql.
            migrationBuilder.Sql(AdminPacksAndMethodsSql.RestorePackSettings);

            migrationBuilder.DropForeignKey(
                name: "fk_billing_countries_credit_packs_country_code_featured_pack_id",
                table: "billing_countries");

            migrationBuilder.DropTable(
                name: "credit_pack_names");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_credit_packs_country_code_id",
                table: "credit_packs");

            migrationBuilder.DropIndex(
                name: "ix_credit_packs_country_position",
                table: "credit_packs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_packs_credits",
                table: "credit_packs");

            migrationBuilder.DropIndex(
                name: "ix_billing_countries_country_code_featured_pack_id",
                table: "billing_countries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_billing_countries_welcome_bonus_credits",
                table: "billing_countries");

            migrationBuilder.DropColumn(
                name: "is_open",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "featured_pack_id",
                table: "billing_countries");

            migrationBuilder.DropColumn(
                name: "version",
                table: "billing_countries");

            migrationBuilder.DropColumn(
                name: "is_on_sale",
                table: "credit_packs");

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_country_code",
                table: "credit_packs",
                columns: CountryCodeCode,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_country_position",
                table: "credit_packs",
                columns: CountryCodePosition,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_featured",
                table: "credit_packs",
                column: "country_code",
                unique: true,
                filter: "is_featured");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_packs_code",
                table: "credit_packs",
                sql: "code ~ '^[a-z][a-z0-9_]{0,31}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_packs_credits",
                table: "credit_packs",
                sql: "credits > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_billing_countries_welcome_bonus_credits",
                table: "billing_countries",
                sql: "welcome_bonus_credits >= 0");
        }
    }
}