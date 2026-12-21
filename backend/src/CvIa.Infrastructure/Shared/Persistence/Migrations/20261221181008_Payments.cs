using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Payments : Migration
    {
        // Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
        private static readonly string[] CountryCodeAndMethodAndPositionAndProvider = ["country_code", "method", "position", "provider"];
        private static readonly string[] ProviderAndProviderRef = ["provider", "provider_ref"];
        private static readonly string[] UserIdAndIdempotencyKey = ["user_id", "idempotency_key"];
        private static readonly string[] CountryCodeAndPosition = ["country_code", "position"];
        private static readonly string[] UserIdAndRequestedAt = ["user_id", "requested_at"];
        private static readonly string[] PaymentIdAndStep = ["payment_id", "step"];
        private static readonly bool[] DescendingFalseTrue = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.CreateTable(
                name: "payment_methods",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    method = table.Column<string>(type: "text", nullable: false),
                    provider = table.Column<string>(type: "text", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_methods", x => new { x.country_code, x.method });
                    table.CheckConstraint("ck_payment_methods_method", "method IN ('mtn_momo', 'orange_money')");
                    table.ForeignKey(
                        name: "fk_payment_methods_billing_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "billing_countries",
                        principalColumn: "country_code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pack_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credits = table.Column<int>(type: "integer", nullable: false),
                    amount_minor = table.Column<long>(type: "bigint", nullable: false),
                    currency = table.Column<string>(type: "char(3)", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.CheckConstraint("ck_payments_amount_minor", "amount_minor > 0");
                    table.CheckConstraint("ck_payments_credits", "credits > 0");
                    table.CheckConstraint("ck_payments_currency", "currency ~ '^[A-Z]{3}$'");
                    table.ForeignKey(
                        name: "fk_payments_credit_packs_pack_id",
                        column: x => x.pack_id,
                        principalTable: "credit_packs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_states",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_states", x => x.id);
                    table.CheckConstraint("ck_payment_states_step", "step IN ('paid')");
                    table.ForeignKey(
                        name: "fk_payment_states_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_collections",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "text", nullable: false),
                    method = table.Column<string>(type: "text", nullable: false),
                    provider_ref = table.Column<string>(type: "text", maxLength: 128, nullable: false),
                    idempotency_key = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_collections", x => x.state_id);
                    table.CheckConstraint("ck_payment_collections_idempotency_key", "idempotency_key ~ '^[A-Za-z0-9_-]{1,64}$'");
                    table.CheckConstraint("ck_payment_collections_method", "method IN ('mtn_momo', 'orange_money')");
                    table.ForeignKey(
                        name: "fk_payment_collections_payment_states_state_id",
                        column: x => x.state_id,
                        principalTable: "payment_states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_completed_steps",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    completed_by = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_completed_steps", x => x.state_id);
                    table.CheckConstraint("ck_payment_completed_steps_outcome", "outcome IN ('confirmed', 'rejected')");
                    table.CheckConstraint("ck_payment_completed_steps_step", "step IN ('paid')");
                    table.ForeignKey(
                        name: "fk_payment_completed_steps_payment_states_state_id",
                        column: x => x.state_id,
                        principalTable: "payment_states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "payment_methods",
                columns: CountryCodeAndMethodAndPositionAndProvider,
                values: new object[,]
                {
                    { "CM", "mtn_momo", (short)1, "simulator" },
                    { "CM", "orange_money", (short)2, "simulator" }
                });

            migrationBuilder.CreateIndex(
                name: "ux_credit_entries_purchase_source",
                table: "credit_entries",
                column: "source_id",
                unique: true,
                filter: "kind = 'purchase'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'purchase')");

            migrationBuilder.CreateIndex(
                name: "ux_payment_collections_provider_ref",
                table: "payment_collections",
                columns: ProviderAndProviderRef,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_payment_collections_user_key",
                table: "payment_collections",
                columns: UserIdAndIdempotencyKey,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_country_position",
                table: "payment_methods",
                columns: CountryCodeAndPosition,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_states_requested",
                table: "payment_states",
                column: "requested_at");

            migrationBuilder.CreateIndex(
                name: "ix_payment_states_user_requested",
                table: "payment_states",
                columns: UserIdAndRequestedAt,
                descending: DescendingFalseTrue);

            migrationBuilder.CreateIndex(
                name: "ux_payment_states_payment_step",
                table: "payment_states",
                columns: PaymentIdAndStep,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_pack_id",
                table: "payments",
                column: "pack_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_user",
                table: "payments",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_collections");

            migrationBuilder.DropTable(
                name: "payment_completed_steps");

            migrationBuilder.DropTable(
                name: "payment_methods");

            migrationBuilder.DropTable(
                name: "payment_states");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropIndex(
                name: "ux_credit_entries_purchase_source",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus')");
        }
    }
}