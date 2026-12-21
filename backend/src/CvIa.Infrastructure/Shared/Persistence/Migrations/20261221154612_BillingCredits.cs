using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BillingCredits : Migration
    {
        // Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
        private static readonly string[] CountryCodeAndWelcomeBonusCredits = ["country_code", "welcome_bonus_credits"];
        private static readonly string[] UserIdAndCreatedAt = ["user_id", "created_at"];
        private static readonly bool[] CreatedAtDescending = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "billing_countries",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    welcome_bonus_credits = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_billing_countries", x => x.country_code);
                    table.CheckConstraint("ck_billing_countries_welcome_bonus_credits", "welcome_bonus_credits >= 0");
                    table.ForeignKey(
                        name: "fk_billing_countries_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "credit_balances",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    available = table.Column<int>(type: "integer", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_balances", x => x.user_id);
                    table.CheckConstraint("ck_credit_balances_available", "available >= 0");
                    table.ForeignKey(
                        name: "fk_credit_balances_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credit_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<int>(type: "integer", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: true),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_entries", x => x.id);
                    table.CheckConstraint("ck_credit_entries_amount", "amount <> 0");
                    table.CheckConstraint("ck_credit_entries_kind", "kind IN ('welcome_bonus')");
                    table.ForeignKey(
                        name: "fk_credit_entries_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "welcome_bonus_grants",
                columns: table => new
                {
                    phone_number_fingerprint = table.Column<byte[]>(type: "bytea", nullable: false),
                    granted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_welcome_bonus_grants", x => x.phone_number_fingerprint);
                });

            migrationBuilder.InsertData(
                table: "billing_countries",
                columns: CountryCodeAndWelcomeBonusCredits,
                values: new object[] { "CM", 5 });

            migrationBuilder.CreateIndex(
                name: "ix_credit_entries_user_created",
                table: "credit_entries",
                columns: UserIdAndCreatedAt,
                descending: CreatedAtDescending);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "billing_countries");

            migrationBuilder.DropTable(
                name: "credit_balances");

            migrationBuilder.DropTable(
                name: "credit_entries");

            migrationBuilder.DropTable(
                name: "welcome_bonus_grants");
        }
    }
}