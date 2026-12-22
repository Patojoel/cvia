using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// UC-023 I1 : la référence du fournisseur quitte <c>payment_collections</c> pour <c>payment_launches</c>, insérée après le lancement.
    /// Les références existantes sont recopiées avant la suppression de la colonne (aucune perte).
    /// Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
    /// </remarks>
    public partial class PaymentLaunches : Migration
    {
        private static readonly string[] ProviderRefColumns = ["provider", "provider_ref"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "payment_launches",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "text", nullable: false),
                    provider_ref = table.Column<string>(type: "text", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_launches", x => x.state_id);
                    table.ForeignKey(
                        name: "fk_payment_launches_payment_collections_state_id",
                        column: x => x.state_id,
                        principalTable: "payment_collections",
                        principalColumn: "state_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO payment_launches (state_id, user_id, provider, provider_ref)
                SELECT state_id, user_id, provider, provider_ref FROM payment_collections;
                """);

            migrationBuilder.CreateIndex(
                name: "ux_payment_launches_provider_ref",
                table: "payment_launches",
                columns: ProviderRefColumns,
                unique: true);

            migrationBuilder.DropIndex(
                name: "ux_payment_collections_provider_ref",
                table: "payment_collections");

            migrationBuilder.DropColumn(
                name: "provider_ref",
                table: "payment_collections");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "provider_ref",
                table: "payment_collections",
                type: "text",
                maxLength: 128,
                nullable: true);

            // Un paiement jamais lancé n'avait pas de place dans l'ancien schéma : il reçoit une référence inventée, unique.
            migrationBuilder.Sql("""
                UPDATE payment_collections c
                SET provider_ref = COALESCE(
                    (SELECT l.provider_ref FROM payment_launches l WHERE l.state_id = c.state_id),
                    'unlaunched-' || c.state_id::text);
                ALTER TABLE payment_collections ALTER COLUMN provider_ref SET NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "ux_payment_collections_provider_ref",
                table: "payment_collections",
                columns: ProviderRefColumns,
                unique: true);

            migrationBuilder.DropTable(
                name: "payment_launches");
        }
    }
}