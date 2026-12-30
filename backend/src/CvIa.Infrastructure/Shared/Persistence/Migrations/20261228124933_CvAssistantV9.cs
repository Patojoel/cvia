using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <summary>UC-112 R9 : la version des consignes qui dit quand une offre à distance est réservée à un autre pays.</summary>
    public partial class CvAssistantV9 : Migration
    {
        private static readonly string[] Columns = ["activated_at", "active_version"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "active_prompt_versions",
                keyColumn: "prompt",
                keyValue: "cv-assistant",
                columns: Columns,
                values: new object[] { new DateTimeOffset(new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "cv-assistant/v9" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "active_prompt_versions",
                keyColumn: "prompt",
                keyValue: "cv-assistant",
                columns: Columns,
                values: new object[] { new DateTimeOffset(new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "cv-assistant/v8" });
        }
    }
}