using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobApplications : Migration
    {
        private static readonly string[] ApplicationThenSent = ["application_id", "sent_at"];
        private static readonly string[] UserThenSent = ["user_id", "sent_at"];
        private static readonly string[] ApplicationThenRecorded = ["application_id", "recorded_at"];
        private static readonly string[] UserThenOffer = ["user_id", "offer_id"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "job_applications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tailored_cv_id = table.Column<Guid>(type: "uuid", nullable: true),
                    note = table.Column<string>(type: "text", maxLength: 2000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_applications", x => x.id);
                    table.ForeignKey(
                        name: "fk_job_applications_job_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "job_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_applications_tailored_cvs_tailored_cv_id",
                        column: x => x.tailored_cv_id,
                        principalTable: "tailored_cvs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_job_applications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_application_sends",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    recipient = table.Column<string>(type: "text", maxLength: 2048, nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_application_sends", x => x.id);
                    table.CheckConstraint("ck_job_application_sends_channel", "channel IN ('email','whatsapp','site')");
                    table.ForeignKey(
                        name: "fk_job_application_sends_job_applications_application_id",
                        column: x => x.application_id,
                        principalTable: "job_applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_job_application_sends_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_application_steps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    occurs_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_application_steps", x => x.id);
                    table.CheckConstraint("ck_job_application_steps_step", "step IN ('waiting','interview','refused','accepted')");
                    table.ForeignKey(
                        name: "fk_job_application_steps_job_applications_application_id",
                        column: x => x.application_id,
                        principalTable: "job_applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_application_steps_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_application_messages",
                columns: table => new
                {
                    send_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", maxLength: 150, nullable: false),
                    body = table.Column<string>(type: "text", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_application_messages", x => x.send_id);
                    table.ForeignKey(
                        name: "fk_job_application_messages_job_application_sends_send_id",
                        column: x => x.send_id,
                        principalTable: "job_application_sends",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_application_messages_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_application_messages_user",
                table: "job_application_messages",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_application_sends_application_sent",
                table: "job_application_sends",
                columns: ApplicationThenSent);

            migrationBuilder.CreateIndex(
                name: "ix_job_application_sends_user_sent",
                table: "job_application_sends",
                columns: UserThenSent);

            migrationBuilder.CreateIndex(
                name: "ix_job_application_steps_application_recorded",
                table: "job_application_steps",
                columns: ApplicationThenRecorded);

            migrationBuilder.CreateIndex(
                name: "ix_job_application_steps_user",
                table: "job_application_steps",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_applications_offer",
                table: "job_applications",
                column: "offer_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_applications_tailored_cv",
                table: "job_applications",
                column: "tailored_cv_id");

            migrationBuilder.CreateIndex(
                name: "ux_job_applications_user_offer",
                table: "job_applications",
                columns: UserThenOffer,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_application_messages");

            migrationBuilder.DropTable(
                name: "job_application_steps");

            migrationBuilder.DropTable(
                name: "job_application_sends");

            migrationBuilder.DropTable(
                name: "job_applications");
        }
    }
}