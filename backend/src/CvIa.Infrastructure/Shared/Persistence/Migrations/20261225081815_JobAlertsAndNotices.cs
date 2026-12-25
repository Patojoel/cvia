using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobAlertsAndNotices : Migration
    {
        private static readonly string[] ByUserAndDate = ["user_id", "found_at"];
        private static readonly string[] ByUserAndUrl = ["user_id", "url_hash"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateTable(
                name: "daily_notices",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    offers = table.Column<int>(type: "integer", nullable: false),
                    deadlines = table.Column<int>(type: "integer", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_notices", x => new { x.user_id, x.day });
                    table.ForeignKey(
                        name: "fk_daily_notices_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deadline_reminder_optouts",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_deadline_reminder_optouts", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_deadline_reminder_optouts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_alerts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job = table.Column<string>(type: "text", maxLength: 100, nullable: false),
                    town = table.Column<string>(type: "text", maxLength: 80, nullable: false),
                    contract_type = table.Column<string>(type: "text", maxLength: 20, nullable: false),
                    min_level = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_alerts", x => x.id);
                    table.CheckConstraint("ck_job_alerts_contract_type", "contract_type IN ('','cdi','cdd','internship','freelance','temporary')");
                    table.CheckConstraint("ck_job_alerts_min_level", "min_level IN ('very_close','close')");
                    table.ForeignKey(
                        name: "fk_job_alerts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "push_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint = table.Column<string>(type: "text", maxLength: 1000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_push_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_push_subscriptions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_alert_offers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    alert_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting = table.Column<string>(type: "jsonb", nullable: false),
                    url_hash = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    level = table.Column<string>(type: "text", maxLength: 10, nullable: false),
                    found_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_alert_offers", x => x.id);
                    table.CheckConstraint("ck_job_alert_offers_level", "level IN ('very_close','close','far')");
                    table.ForeignKey(
                        name: "fk_job_alert_offers_job_alerts_alert_id",
                        column: x => x.alert_id,
                        principalTable: "job_alerts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_alert_offers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_alert_searches_searched",
                table: "alert_searches",
                column: "searched_at");

            migrationBuilder.CreateIndex(
                name: "ix_job_alert_offers_alert",
                table: "job_alert_offers",
                column: "alert_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_alert_offers_found",
                table: "job_alert_offers",
                column: "found_at");

            migrationBuilder.CreateIndex(
                name: "ix_job_alert_offers_user_found",
                table: "job_alert_offers",
                columns: ByUserAndDate);

            migrationBuilder.CreateIndex(
                name: "ux_job_alert_offers_user_url",
                table: "job_alert_offers",
                columns: ByUserAndUrl,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_job_alerts_user",
                table: "job_alerts",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_user",
                table: "push_subscriptions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_push_subscriptions_endpoint",
                table: "push_subscriptions",
                column: "endpoint",
                unique: true);

            // La tâche du jour cherche une date limite dans les fiches de tous les comptes (UC-104) ; EF ne sait pas décrire un index sur une
            // expression.
            migrationBuilder.Sql("CREATE INDEX ix_job_offer_sheets_deadline ON job_offer_sheets ((sheet->>'deadline'));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX ix_job_offer_sheets_deadline;");

            migrationBuilder.DropTable(
                name: "alert_searches");

            migrationBuilder.DropTable(
                name: "daily_notices");

            migrationBuilder.DropTable(
                name: "deadline_reminder_optouts");

            migrationBuilder.DropTable(
                name: "job_alert_offers");

            migrationBuilder.DropTable(
                name: "push_subscriptions");

            migrationBuilder.DropTable(
                name: "job_alerts");
        }
    }
}