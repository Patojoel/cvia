using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobOffers : Migration
    {
        private static readonly string[] JobOffersUserCreatedColumns = ["user_id", "created_at"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "reservation_id",
                table: "ai_jobs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "job_offers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_offers", x => x.id);
                    table.CheckConstraint("ck_job_offers_source", "source IN ('text','image','link')");
                    table.ForeignKey(
                        name: "fk_job_offers_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_offers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_offer_sheets",
                columns: table => new
                {
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sheet = table.Column<string>(type: "jsonb", nullable: false),
                    language = table.Column<string>(type: "text", maxLength: 2, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_offer_sheets", x => x.offer_id);
                    table.CheckConstraint("ck_job_offer_sheets_language", "language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_job_offer_sheets_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_offer_sheets_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_offer_sheets_user_id",
                table: "job_offer_sheets",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_offers_user_created",
                table: "job_offers",
                columns: JobOffersUserCreatedColumns);

            migrationBuilder.CreateIndex(
                name: "ux_job_offers_job",
                table: "job_offers",
                column: "job_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_offer_sheets");

            migrationBuilder.DropTable(
                name: "job_offers");

            migrationBuilder.AlterColumn<Guid>(
                name: "reservation_id",
                table: "ai_jobs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}