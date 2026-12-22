using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// UC-024 et UC-025 : part offerte du solde, échéances, réservations. <c>offered</c> est recalculé pour les soldes existants : les
    /// crédits de bienvenue reçus, dans la limite du solde (aucun crédit n'a encore été dépensé avant ce cas d'usage).
    /// Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
    /// </remarks>
    public partial class CreditLifecycle : Migration
    {
        private static readonly string[] KindSourceColumns = ["kind", "source_id"];
        private static readonly string[] UserSourceColumns = ["user_id", "source_id"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_credit_entries_purchase_source",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_amount",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.AddColumn<int>(
                name: "offered",
                table: "credit_balances",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE credit_balances b
                SET offered = LEAST(b.available, COALESCE(
                    (SELECT SUM(e.amount) FROM credit_entries e WHERE e.user_id = b.user_id AND e.kind = 'welcome_bonus'), 0));
                """);

            migrationBuilder.CreateTable(
                name: "credit_reservations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credits = table.Column<int>(type: "integer", nullable: false),
                    offered_credits = table.Column<int>(type: "integer", nullable: false),
                    reserved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_reservations", x => x.id);
                    table.CheckConstraint("ck_credit_reservations_credits", "credits > 0");
                    table.CheckConstraint("ck_credit_reservations_offered_credits", "offered_credits >= 0 AND offered_credits <= credits");
                    table.ForeignKey(
                        name: "fk_credit_reservations_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credit_reservation_completed_steps",
                columns: table => new
                {
                    reservation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_reservation_completed_steps", x => x.reservation_id);
                    table.CheckConstraint("ck_credit_reservation_completed_steps_outcome", "outcome IN ('debited', 'refunded')");
                    table.ForeignKey(
                        name: "fk_credit_reservation_completed_steps_credit_reservations_rese",
                        column: x => x.reservation_id,
                        principalTable: "credit_reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_credit_entries_welcome_expires",
                table: "credit_entries",
                column: "expires_at",
                filter: "kind = 'welcome_bonus'");

            migrationBuilder.CreateIndex(
                name: "ux_credit_entries_kind_source",
                table: "credit_entries",
                columns: KindSourceColumns,
                unique: true,
                filter: "source_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_amount",
                table: "credit_entries",
                sql: "amount <> 0 OR kind = 'expiry'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'purchase', 'expiry', 'debit', 'refund')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_balances_offered",
                table: "credit_balances",
                sql: "offered >= 0 AND offered <= available");

            migrationBuilder.CreateIndex(
                name: "ux_credit_reservations_user_source",
                table: "credit_reservations",
                columns: UserSourceColumns,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credit_reservation_completed_steps");

            migrationBuilder.DropTable(
                name: "credit_reservations");

            migrationBuilder.DropIndex(
                name: "ix_credit_entries_welcome_expires",
                table: "credit_entries");

            migrationBuilder.DropIndex(
                name: "ux_credit_entries_kind_source",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_amount",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_balances_offered",
                table: "credit_balances");

            migrationBuilder.DropColumn(
                name: "offered",
                table: "credit_balances");

            migrationBuilder.CreateIndex(
                name: "ux_credit_entries_purchase_source",
                table: "credit_entries",
                column: "source_id",
                unique: true,
                filter: "kind = 'purchase'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_amount",
                table: "credit_entries",
                sql: "amount <> 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'purchase')");
        }
    }
}