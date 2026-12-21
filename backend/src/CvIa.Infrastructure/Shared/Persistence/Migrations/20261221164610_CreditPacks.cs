using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreditPacks : Migration
    {
        private static readonly string[] CreditPackColumns = ["id", "code", "country_code", "credits", "is_featured", "position", "price_minor"];
        private static readonly string[] CountryCodeAndCode = ["country_code", "code"];
        private static readonly string[] CountryCodeAndPosition = ["country_code", "position"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "billing_countries",
                type: "char(3)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "credit_packs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    credits = table.Column<int>(type: "integer", nullable: false),
                    price_minor = table.Column<long>(type: "bigint", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_packs", x => x.id);
                    table.CheckConstraint("ck_credit_packs_code", "code ~ '^[a-z][a-z0-9_]{0,31}$'");
                    table.CheckConstraint("ck_credit_packs_credits", "credits > 0");
                    table.CheckConstraint("ck_credit_packs_price_minor", "price_minor > 0");
                    table.ForeignKey(
                        name: "fk_credit_packs_billing_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "billing_countries",
                        principalColumn: "country_code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "billing_countries",
                keyColumn: "country_code",
                keyValue: "CM",
                column: "currency",
                value: "XAF");

            migrationBuilder.InsertData(
                table: "credit_packs",
                columns: CreditPackColumns,
                values: new object[,]
                {
                    { new Guid("0193f2c0-0000-7000-8000-000000000001"), "discovery", "CM", 10, false, (short)1, 1000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000002"), "standard", "CM", 30, true, (short)2, 2500L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000003"), "pro", "CM", 70, false, (short)3, 5000L }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_billing_countries_currency",
                table: "billing_countries",
                sql: "currency ~ '^[A-Z]{3}$'");

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_country_code",
                table: "credit_packs",
                columns: CountryCodeAndCode,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_country_position",
                table: "credit_packs",
                columns: CountryCodeAndPosition,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_credit_packs_featured",
                table: "credit_packs",
                column: "country_code",
                unique: true,
                filter: "is_featured");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credit_packs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_billing_countries_currency",
                table: "billing_countries");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "billing_countries");
        }
    }
}