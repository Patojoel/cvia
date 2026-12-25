using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WrittenMessagesAndEuropass : Migration
    {
        private static readonly string[] UserOffer = ["user_id", "offer_id"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_document_countries_default_format",
                table: "document_countries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cv_layouts_format",
                table: "cv_layouts");

            migrationBuilder.CreateTable(
                name: "written_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", maxLength: 150, nullable: true),
                    body = table.Column<string>(type: "text", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_written_messages", x => x.id);
                    table.CheckConstraint("ck_written_messages_channel", "channel IN ('email','whatsapp')");
                    table.ForeignKey(
                        name: "fk_written_messages_ai_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "ai_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_written_messages_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_written_messages_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_document_countries_default_format",
                table: "document_countries",
                sql: "default_format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa', 'europass')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cv_layouts_format",
                table: "cv_layouts",
                sql: "format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa', 'europass')");

            migrationBuilder.CreateIndex(
                name: "ix_written_messages_offer",
                table: "written_messages",
                column: "offer_id");

            migrationBuilder.CreateIndex(
                name: "ix_written_messages_user_offer",
                table: "written_messages",
                columns: UserOffer);

            migrationBuilder.CreateIndex(
                name: "ux_written_messages_job",
                table: "written_messages",
                column: "job_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Un format retiré ne peut plus être choisi : la mise en page revient au format France, le plus proche.
            migrationBuilder.Sql("UPDATE cv_layouts SET format = 'france' WHERE format = 'europass'");

            migrationBuilder.DropTable(
                name: "written_messages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_document_countries_default_format",
                table: "document_countries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cv_layouts_format",
                table: "cv_layouts");

            migrationBuilder.AddCheckConstraint(
                name: "ck_document_countries_default_format",
                table: "document_countries",
                sql: "default_format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cv_layouts_format",
                table: "cv_layouts",
                sql: "format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa')");
        }
    }
}