using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneTimeCodes : Migration
    {
        private static readonly string[] DeviceSentColumns = ["device_id", "sent_at"];
        private static readonly string[] PhoneSentColumns = ["phone_fingerprint", "sent_at"];
        private static readonly bool[] PhoneSentDescending = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "one_time_codes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone_fingerprint = table.Column<byte[]>(type: "bytea", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_one_time_codes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "one_time_code_contexts",
                columns: table => new
                {
                    one_time_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    channel = table.Column<string>(type: "text", nullable: false),
                    ui_language = table.Column<string>(type: "text", nullable: false),
                    terms_version = table.Column<string>(type: "text", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_one_time_code_contexts", x => x.one_time_code_id);
                    table.CheckConstraint("ck_one_time_code_contexts_channel", "channel IN ('sms','whatsapp')");
                    table.CheckConstraint("ck_one_time_code_contexts_ui_language", "ui_language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_one_time_code_contexts_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_one_time_code_contexts_one_time_codes_one_time_code_id",
                        column: x => x.one_time_code_id,
                        principalTable: "one_time_codes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "one_time_code_states",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    one_time_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_one_time_code_states", x => x.id);
                    table.ForeignKey(
                        name: "fk_one_time_code_states_one_time_codes_one_time_code_id",
                        column: x => x.one_time_code_id,
                        principalTable: "one_time_codes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "one_time_code_completed_steps",
                columns: table => new
                {
                    state_id = table.Column<Guid>(type: "uuid", nullable: false),
                    one_time_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_one_time_code_completed_steps", x => x.state_id);
                    table.CheckConstraint("ck_one_time_code_completed_steps_outcome", "outcome IN ('confirmed','rejected')");
                    table.ForeignKey(
                        name: "fk_one_time_code_completed_steps_codes",
                        column: x => x.one_time_code_id,
                        principalTable: "one_time_codes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_one_time_code_completed_steps_states",
                        column: x => x.state_id,
                        principalTable: "one_time_code_states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_one_time_code_completed_steps_code",
                table: "one_time_code_completed_steps",
                column: "one_time_code_id");

            migrationBuilder.CreateIndex(
                name: "ix_one_time_code_contexts_country_code",
                table: "one_time_code_contexts",
                column: "country_code");

            migrationBuilder.CreateIndex(
                name: "ix_one_time_code_states_code",
                table: "one_time_code_states",
                column: "one_time_code_id");

            migrationBuilder.CreateIndex(
                name: "ix_one_time_codes_device_sent",
                table: "one_time_codes",
                columns: DeviceSentColumns);

            migrationBuilder.CreateIndex(
                name: "ix_one_time_codes_phone_sent",
                table: "one_time_codes",
                columns: PhoneSentColumns,
                descending: PhoneSentDescending);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "one_time_code_completed_steps");

            migrationBuilder.DropTable(
                name: "one_time_code_contexts");

            migrationBuilder.DropTable(
                name: "one_time_code_states");

            migrationBuilder.DropTable(
                name: "one_time_codes");
        }
    }
}