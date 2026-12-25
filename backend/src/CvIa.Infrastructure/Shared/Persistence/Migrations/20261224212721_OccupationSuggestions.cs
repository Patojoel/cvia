using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OccupationSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "occupation_suggestions",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    title_key = table.Column<string>(type: "text", nullable: false),
                    tasks = table.Column<string[]>(type: "text[]", nullable: false),
                    skills = table.Column<string[]>(type: "text[]", nullable: false),
                    degrees = table.Column<string[]>(type: "text[]", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_occupation_suggestions", x => new { x.country_code, x.language, x.title_key });
                    table.CheckConstraint("ck_occupation_suggestions_language", "language IN ('fr','en')");
                    table.CheckConstraint("ck_occupation_suggestions_sizes", "cardinality(tasks) <= 8 AND cardinality(skills) <= 10 AND cardinality(degrees) <= 6");
                    table.CheckConstraint("ck_occupation_suggestions_title", "char_length(title_key) <= 60");
                    table.ForeignKey(
                        name: "fk_occupation_suggestions_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "occupation_suggestions");
        }
    }
}