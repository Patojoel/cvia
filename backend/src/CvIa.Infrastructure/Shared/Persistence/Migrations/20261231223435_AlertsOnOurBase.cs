using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlertsOnOurBase : Migration
    {
        private static readonly string[] UserAndUrl = ["user_id", "url_hash"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_job_searches_ai_jobs_job_id",
                table: "job_searches");

            migrationBuilder.DropTable(
                name: "alert_searches");

            migrationBuilder.DropIndex(
                name: "ux_job_searches_job",
                table: "job_searches");

            migrationBuilder.DropIndex(
                name: "ux_job_alert_offers_user_url",
                table: "job_alert_offers");

            migrationBuilder.DropColumn(
                name: "job_id",
                table: "job_searches");

            migrationBuilder.DropColumn(
                name: "url_hash",
                table: "job_alert_offers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "job_id",
                table: "job_searches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "url_hash",
                table: "job_alert_offers",
                type: "text",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Un résumé différent par ligne, sinon l'index unique refuserait les offres déjà là.
            migrationBuilder.Sql("UPDATE job_alert_offers SET url_hash = id::text");

            migrationBuilder.CreateTable(
                name: "alert_searches",
                columns: table => new
                {
                    query_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    postings = table.Column<string>(type: "jsonb", nullable: false),
                    searched_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_alert_searches", x => x.query_hash);
                });

            migrationBuilder.CreateIndex(
                name: "ux_job_searches_job",
                table: "job_searches",
                column: "job_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_job_alert_offers_user_url",
                table: "job_alert_offers",
                columns: UserAndUrl,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_alert_searches_searched",
                table: "alert_searches",
                column: "searched_at");

            migrationBuilder.AddForeignKey(
                name: "fk_job_searches_ai_jobs_job_id",
                table: "job_searches",
                column: "job_id",
                principalTable: "ai_jobs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}