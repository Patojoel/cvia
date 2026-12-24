using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminRolesAndAudit : Migration
    {
        private static readonly string[] ActionThenOccurred = ["action", "occurred_at", "id"];
        private static readonly bool[] ActionThenNewestFirst = [false, true, true];
        private static readonly string[] Occurred = ["occurred_at", "id"];
        private static readonly bool[] EveryColumnDescending = [];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "admin_audit_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    target_id = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 500, nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_admin_audit_entries", x => x.id);
                    table.CheckConstraint("ck_admin_audit_entries_action", "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated')");
                });

            migrationBuilder.CreateTable(
                name: "user_admin_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    granted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_admin_roles", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_user_admin_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "admin_audit_changes",
                columns: table => new
                {
                    entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    field = table.Column<string>(type: "text", maxLength: 40, nullable: false),
                    before = table.Column<string>(type: "text", maxLength: 200, nullable: true),
                    after = table.Column<string>(type: "text", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_admin_audit_changes", x => new { x.entry_id, x.field });
                    table.ForeignKey(
                        name: "fk_admin_audit_changes_admin_audit_entries_entry_id",
                        column: x => x.entry_id,
                        principalTable: "admin_audit_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_admin_audit_entries_action_occurred",
                table: "admin_audit_entries",
                columns: ActionThenOccurred,
                descending: ActionThenNewestFirst);

            migrationBuilder.CreateIndex(
                name: "ix_admin_audit_entries_occurred",
                table: "admin_audit_entries",
                columns: Occurred,
                descending: EveryColumnDescending);

            // UC-073 R2 : le journal est en ajout seul, la base refuse UPDATE et DELETE (TRUNCATE n'est pas concerné).
            migrationBuilder.Sql("""
                CREATE FUNCTION refuse_admin_audit_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'the admin audit journal is append-only' USING ERRCODE = 'restrict_violation';
                END;
                $$;

                CREATE TRIGGER trg_admin_audit_entries_append_only
                    BEFORE UPDATE OR DELETE ON admin_audit_entries
                    FOR EACH ROW EXECUTE FUNCTION refuse_admin_audit_change();

                CREATE TRIGGER trg_admin_audit_changes_append_only
                    BEFORE UPDATE OR DELETE ON admin_audit_changes
                    FOR EACH ROW EXECUTE FUNCTION refuse_admin_audit_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_audit_changes");

            migrationBuilder.DropTable(
                name: "user_admin_roles");

            migrationBuilder.DropTable(
                name: "admin_audit_entries");

            migrationBuilder.Sql("DROP FUNCTION refuse_admin_audit_change();");
        }
    }
}