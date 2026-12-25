using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreditAdjustments : Migration
    {
        private static readonly string[] AdminThenKey = ["admin_id", "idempotency_key"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.CreateTable(
                name: "credit_adjustments",
                columns: table => new
                {
                    entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    idempotency_key = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_adjustments", x => x.entry_id);
                    table.CheckConstraint("ck_credit_adjustments_reason", "reason IN ('task_refund', 'uncredited_payment', 'commercial_gesture', 'error_reversal')");
                    table.ForeignKey(
                        name: "fk_credit_adjustments_credit_entries_entry_id",
                        column: x => x.entry_id,
                        principalTable: "credit_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_credit_adjustments_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'referral_bonus', 'purchase', 'expiry', 'debit', 'refund', 'adjustment')");

            migrationBuilder.CreateIndex(
                name: "ix_credit_adjustments_user_id",
                table: "credit_adjustments",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_credit_adjustments_admin_key",
                table: "credit_adjustments",
                columns: AdminThenKey,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credit_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'referral_bonus', 'purchase', 'expiry', 'debit', 'refund')");
        }
    }
}