using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional
#pragma warning disable CA1861 // Code généré par EF : une migration ne s'exécute qu'une fois

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class JobSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.CreateTable(
                name: "prepared_countries",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    ready_since = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prepared_countries", x => x.country_code);
                    table.CheckConstraint("ck_prepared_countries_code", "country_code ~ '^[A-Z]{2}$'");
                });

            migrationBuilder.CreateTable(
                name: "job_sources",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    name = table.Column<string>(type: "text", maxLength: 200, nullable: false),
                    category = table.Column<string>(type: "text", maxLength: 100, nullable: false),
                    site_url = table.Column<string>(type: "text", maxLength: 2048, nullable: false),
                    site_key = table.Column<string>(type: "text", maxLength: 2048, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_sources", x => x.id);
                    table.ForeignKey(
                        name: "fk_job_sources_prepared_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "prepared_countries",
                        principalColumn: "country_code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_source_accesses",
                columns: table => new
                {
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    list_url = table.Column<string>(type: "text", maxLength: 2048, nullable: true),
                    mode = table.Column<string>(type: "text", nullable: true),
                    platform = table.Column<string>(type: "text", maxLength: 50, nullable: true),
                    link_filter = table.Column<string>(type: "text", maxLength: 500, nullable: true),
                    request_body = table.Column<string>(type: "text", maxLength: 4000, nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_accesses", x => x.source_id);
                    table.CheckConstraint("ck_job_source_accesses_mode", "mode IN ('html','api','sitemap','rss','browser','manual')");
                    table.ForeignKey(
                        name: "fk_job_source_accesses_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_source_states",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 500, nullable: true),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_states", x => x.id);
                    table.CheckConstraint("ck_job_source_states_reason", "step <> 'discarded' OR reason IS NOT NULL");
                    table.CheckConstraint("ck_job_source_states_step", "step IN ('to_check','active','stopped','broken','discarded')");
                    table.ForeignKey(
                        name: "fk_job_source_states_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_source_completed_steps",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_source_completed_steps", x => x.state_id);
                    table.CheckConstraint("ck_job_source_completed_steps_outcome", "outcome IN ('confirmed','rejected')");
                    table.ForeignKey(
                        name: "fk_job_source_completed_steps_job_source_states_state_id",
                        column: x => x.state_id,
                        principalTable: "job_source_states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_source_completed_steps_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "prepared_countries",
                columns: new[] { "country_code", "position", "ready_since" },
                values: new object[,]
                {
                    { "CA", (short)2, null },
                    { "CI", (short)3, null },
                    { "CM", (short)1, null },
                    { "SN", (short)4, null }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated','job_sources.imported')");

            migrationBuilder.CreateIndex(
                name: "ix_job_source_completed_steps_source",
                table: "job_source_completed_steps",
                columns: new[] { "source_id", "completed_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_job_source_states_source",
                table: "job_source_states",
                columns: new[] { "source_id", "requested_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_job_sources_country_site",
                table: "job_sources",
                columns: new[] { "country_code", "site_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_source_accesses");

            migrationBuilder.DropTable(
                name: "job_source_completed_steps");

            migrationBuilder.DropTable(
                name: "job_source_states");

            migrationBuilder.DropTable(
                name: "job_sources");

            migrationBuilder.DropTable(
                name: "prepared_countries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_audit_entries_action",
                table: "admin_audit_entries",
                sql: "action IN ('admin_role.granted','admin_role.revoked','support_view.opened','credits.adjusted','credit_pack.added','credit_pack.revised','credit_pack.featured','credit_pack.put_on_sale','credit_pack.withdrawn','payment_method.opened','payment_method.closed','country.welcome_bonus_set','country.default_language_set','currency.usd_rate_set','prompt.version_activated')");
        }
    }
}