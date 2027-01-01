using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreditSpendByMonth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_credit_reservation_completed_steps_completed_at",
                table: "credit_reservation_completed_steps",
                column: "completed_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_credit_reservation_completed_steps_completed_at",
                table: "credit_reservation_completed_steps");
        }
    }
}