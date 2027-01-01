using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProviderBudgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "provider_budgets",
                columns: table => new
                {
                    provider = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    limit_usd_micros = table.Column<long>(type: "bigint", nullable: false),
                    used_usd_micros = table.Column<long>(type: "bigint", nullable: false),
                    renews_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_provider_budgets", x => x.provider);
                    table.CheckConstraint("ck_provider_budgets_amounts", "limit_usd_micros >= 0 AND used_usd_micros >= 0");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "provider_budgets");
        }
    }
}