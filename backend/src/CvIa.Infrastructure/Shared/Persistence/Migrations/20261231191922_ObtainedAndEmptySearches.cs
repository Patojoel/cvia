using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ObtainedAndEmptySearches : Migration
    {
        private static readonly string[] EmptySearchColumns = ["user_id", "country_code", "job", "town", "searched_on"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "empty_searches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "text", maxLength: 2, nullable: false),
                    job = table.Column<string>(type: "text", maxLength: 60, nullable: false),
                    town = table.Column<string>(type: "text", maxLength: 60, nullable: false),
                    searched_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_empty_searches", x => x.id);
                    table.ForeignKey(
                        name: "fk_empty_searches_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "obtained_postings",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fingerprint = table.Column<string>(type: "text", maxLength: 64, nullable: false),
                    obtained_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obtained_postings", x => new { x.user_id, x.fingerprint });
                    table.ForeignKey(
                        name: "fk_obtained_postings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_remote",
                table: "job_postings",
                column: "posted_on",
                descending: Array.Empty<bool>(),
                filter: "is_remote")
                .Annotation("Npgsql:IndexNullSortOrder", new[] { NullSortOrder.NullsLast });

            migrationBuilder.CreateIndex(
                name: "ix_empty_searches_searched_on",
                table: "empty_searches",
                column: "searched_on");

            migrationBuilder.CreateIndex(
                name: "ux_empty_searches_user_search_day",
                table: "empty_searches",
                columns: EmptySearchColumns,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_obtained_postings_obtained_at",
                table: "obtained_postings",
                column: "obtained_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "empty_searches");

            migrationBuilder.DropTable(
                name: "obtained_postings");

            migrationBuilder.DropIndex(
                name: "ix_job_postings_remote",
                table: "job_postings");
        }
    }
}