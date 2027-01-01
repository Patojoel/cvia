using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PostingRemovalAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated','job_sources.imported','job_source.changed','job_source.step','job_posting.removed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated','job_sources.imported','job_source.changed','job_source.step')");
        }
    }
}