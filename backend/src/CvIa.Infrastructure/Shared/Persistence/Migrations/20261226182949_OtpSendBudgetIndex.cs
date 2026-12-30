using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OtpSendBudgetIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_one_time_codes_sent",
                table: "one_time_codes",
                column: "sent_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_one_time_codes_sent",
                table: "one_time_codes");
        }
    }
}