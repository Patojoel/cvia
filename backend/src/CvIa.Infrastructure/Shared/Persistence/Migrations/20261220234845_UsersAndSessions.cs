using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UsersAndSessions : Migration
    {
        // Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
        private static readonly string[] UserIdAndId = ["user_id", "id"];
        private static readonly string[] UserIdAndSessionId = ["user_id", "session_id"];
        private static readonly string[] UserIdAndStateId = ["user_id", "state_id"];
        private static readonly string[] SessionIssued = ["user_id", "session_id", "issued_at"];
        private static readonly bool[] DescendingLast = [false, false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    ui_language = table.Column<string>(type: "text", nullable: false),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_ui_language", "ui_language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_users_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sessions", x => x.id);
                    table.UniqueConstraint("ux_sessions_user_id_id", x => new { x.user_id, x.id });
                    table.ForeignKey(
                        name: "fk_sessions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_emails",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_emails", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_user_emails_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_google_identities",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    google_id = table.Column<string>(type: "text", nullable: false),
                    linked_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_google_identities", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_user_google_identities_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_registrations",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    terms_version = table.Column<string>(type: "text", maxLength: 32, nullable: false),
                    terms_accepted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    referral_code = table.Column<string>(type: "text", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_registrations", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_user_registrations_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_refresh_tokens",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_session_refresh_tokens", x => x.state_id);
                    table.ForeignKey(
                        name: "fk_session_refresh_tokens_sessions_user_id_session_id",
                        columns: x => new { x.user_id, x.session_id },
                        principalTable: "sessions",
                        principalColumns: UserIdAndId,
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_states",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_session_states", x => x.id);
                    table.UniqueConstraint("ux_session_states_user_id_id", x => new { x.user_id, x.id });
                    table.CheckConstraint("ck_session_states_step", "step IN ('opened','renewed','logged_out','revoked')");
                    table.ForeignKey(
                        name: "fk_session_states_sessions_user_id_session_id",
                        columns: x => new { x.user_id, x.session_id },
                        principalTable: "sessions",
                        principalColumns: UserIdAndId,
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_completed_steps",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_session_completed_steps", x => x.state_id);
                    table.ForeignKey(
                        name: "fk_session_completed_steps_sessions",
                        columns: x => new { x.user_id, x.session_id },
                        principalTable: "sessions",
                        principalColumns: UserIdAndId,
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_session_completed_steps_states",
                        columns: x => new { x.user_id, x.state_id },
                        principalTable: "session_states",
                        principalColumns: UserIdAndId,
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_session_completed_steps_user_id_session_id",
                table: "session_completed_steps",
                columns: UserIdAndSessionId);

            migrationBuilder.CreateIndex(
                name: "ix_session_completed_steps_user_id_state_id",
                table: "session_completed_steps",
                columns: UserIdAndStateId,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_session_refresh_tokens_session_issued",
                table: "session_refresh_tokens",
                columns: SessionIssued,
                descending: DescendingLast);

            migrationBuilder.CreateIndex(
                name: "ux_session_refresh_tokens_token_hash",
                table: "session_refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_session_states_user_session",
                table: "session_states",
                columns: UserIdAndSessionId);

            migrationBuilder.CreateIndex(
                name: "ux_user_emails_email",
                table: "user_emails",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_user_google_identities_google_id",
                table: "user_google_identities",
                column: "google_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_country_code",
                table: "users",
                column: "country_code");

            migrationBuilder.CreateIndex(
                name: "ux_users_phone_number",
                table: "users",
                column: "phone_number",
                unique: true,
                filter: "phone_number IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "session_completed_steps");

            migrationBuilder.DropTable(
                name: "session_refresh_tokens");

            migrationBuilder.DropTable(
                name: "user_emails");

            migrationBuilder.DropTable(
                name: "user_google_identities");

            migrationBuilder.DropTable(
                name: "user_registrations");

            migrationBuilder.DropTable(
                name: "session_states");

            migrationBuilder.DropTable(
                name: "sessions");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}