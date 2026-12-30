using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotchPayForCameroon : Migration
    {
        // Des champs et non des tableaux en ligne : CA1861.
        private static readonly string[] Key = ["country_code", "method"];
        private static readonly object[] MtnMomo = ["CM", "mtn_momo"];
        private static readonly object[] OrangeMoney = ["CM", "orange_money"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "payment_methods",
                keyColumns: Key,
                keyValues: MtnMomo,
                column: "provider",
                value: "notchpay");

            migrationBuilder.UpdateData(
                table: "payment_methods",
                keyColumns: Key,
                keyValues: OrangeMoney,
                column: "provider",
                value: "notchpay");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "payment_methods",
                keyColumns: Key,
                keyValues: MtnMomo,
                column: "provider",
                value: "simulator");

            migrationBuilder.UpdateData(
                table: "payment_methods",
                keyColumns: Key,
                keyValues: OrangeMoney,
                column: "provider",
                value: "simulator");
        }
    }
}