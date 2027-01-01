using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Trades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "trades",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name_fr = table.Column<string>(type: "text", nullable: false),
                    name_en = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trades", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "trade_names",
                columns: table => new
                {
                    name_key = table.Column<string>(type: "text", nullable: false),
                    trade_code = table.Column<string>(type: "text", nullable: false),
                    origin = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trade_names", x => new { x.name_key, x.trade_code });
                    table.CheckConstraint("ck_trade_names_origin", "origin IN ('seed','ai')");
                    table.ForeignKey(
                        name: "fk_trade_names_trades_trade_code",
                        column: x => x.trade_code,
                        principalTable: "trades",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_trade_names_trade_code",
                table: "trade_names",
                column: "trade_code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trade_names");

            migrationBuilder.DropTable(
                name: "trades");
        }
    }
}