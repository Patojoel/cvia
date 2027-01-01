using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSourceControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.CreateTable(
                name: "job_source_robots",
                columns: table => new
                {
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    checked_url = table.Column<string>(type: "text", maxLength: 2048, nullable: false),
                    verdict = table.Column<string>(type: "text", nullable: false),
                    delay_seconds = table.Column<int>(type: "integer", nullable: true),
                    checked_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_robots", x => x.source_id);
                    table.CheckConstraint("ck_job_source_robots_verdict", "verdict IN ('allowed','forbidden','unreachable')");
                    table.ForeignKey(
                        name: "fk_job_source_robots_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_source_terms",
                columns: table => new
                {
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    verdict = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", maxLength: 1000, nullable: false),
                    reviewer_name = table.Column<string>(type: "text", maxLength: 100, nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_terms", x => x.source_id);
                    table.CheckConstraint("ck_job_source_terms_verdict", "verdict IN ('silent','allowed','forbidden','link_required')");
                    table.ForeignKey(
                        name: "fk_job_source_terms_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated','job_sources.imported','job_source.changed','job_source.step')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_source_robots");

            migrationBuilder.DropTable(
                name: "job_source_terms");

            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated','job_sources.imported')");
        }
    }
}