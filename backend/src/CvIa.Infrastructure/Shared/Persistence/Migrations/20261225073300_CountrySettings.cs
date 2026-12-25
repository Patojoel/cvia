using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CountrySettings : Migration
    {
        private static readonly string[] RateColumns = ["currency", "minor_per_usd", "set_at", "version"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "countries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "usd_exchange_rates",
                columns: table => new
                {
                    currency = table.Column<string>(type: "char(3)", nullable: false),
                    minor_per_usd = table.Column<long>(type: "bigint", nullable: false),
                    set_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usd_exchange_rates", x => x.currency);
                    table.CheckConstraint("ck_usd_exchange_rates_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_usd_exchange_rates_minor_per_usd", "minor_per_usd > 0");
                });

            migrationBuilder.InsertData(
                table: "usd_exchange_rates",
                columns: RateColumns,
                values: new object[] { "XAF", 600L, new DateTimeOffset(new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "usd_exchange_rates");

            migrationBuilder.DropColumn(
                name: "version",
                table: "countries");
        }
    }
}