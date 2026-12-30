using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WhatsAppOnlyForCameroon : Migration
    {
        // Des champs et non des tableaux en ligne : CA1861.
        private static readonly string[] WhatsAppOnly = ["whatsapp"];
        private static readonly string[] SmsOnly = ["sms"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "countries",
                keyColumn: "code",
                keyValue: "CM",
                column: "otp_channels",
                value: WhatsAppOnly);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "countries",
                keyColumn: "code",
                keyValue: "CM",
                column: "otp_channels",
                value: SmsOnly);
        }
    }
}