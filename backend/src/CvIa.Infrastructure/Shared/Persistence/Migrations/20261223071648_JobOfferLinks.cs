using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobOfferLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "job_id",
                table: "job_offers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "job_offer_link_readings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    url_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    url = table.Column<string>(type: "text", maxLength: 2048, nullable: false),
                    sheet = table.Column<string>(type: "jsonb", nullable: false),
                    language = table.Column<string>(type: "text", maxLength: 2, nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_offer_link_readings", x => x.id);
                    table.CheckConstraint("ck_job_offer_link_readings_language", "language IN ('fr','en')");
                });

            migrationBuilder.CreateIndex(
                name: "ux_job_offer_link_readings_url_hash",
                table: "job_offer_link_readings",
                column: "url_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_offer_link_readings");

            migrationBuilder.AlterColumn<Guid>(
                name: "job_id",
                table: "job_offers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}