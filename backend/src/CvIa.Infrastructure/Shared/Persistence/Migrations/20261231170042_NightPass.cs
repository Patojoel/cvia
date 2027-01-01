using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1861 // Code généré par EF : une migration ne s'exécute qu'une fois

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NightPass : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls");

            migrationBuilder.CreateTable(
                name: "job_postings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    is_remote = table.Column<bool>(type: "boolean", nullable: false),
                    residents_only = table.Column<bool>(type: "boolean", nullable: false),
                    search_words = table.Column<string[]>(type: "text[]", nullable: false),
                    posted_on = table.Column<DateOnly>(type: "date", nullable: true),
                    visible_until = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_postings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "removed_postings",
                columns: table => new
                {
                    fingerprint = table.Column<string>(type: "text", nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_removed_postings", x => x.fingerprint);
                });

            migrationBuilder.CreateTable(
                name: "source_pages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    url = table.Column<string>(type: "text", maxLength: 1000, nullable: false),
                    list_hash = table.Column<string>(type: "text", nullable: false),
                    listed_on = table.Column<DateOnly>(type: "date", nullable: true),
                    first_seen_on = table.Column<DateOnly>(type: "date", nullable: false),
                    last_seen_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_source_pages", x => x.id);
                    table.CheckConstraint("ck_source_pages_url", "char_length(url) <= 1000");
                    table.ForeignKey(
                        name: "fk_source_pages_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "source_readings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    night = table.Column<DateOnly>(type: "date", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_source_readings", x => x.id);
                    table.ForeignKey(
                        name: "fk_source_readings_job_sources_source_id",
                        column: x => x.source_id,
                        principalTable: "job_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_posting_contacts",
                columns: table => new
                {
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_posting_contacts", x => x.posting_id);
                    table.ForeignKey(
                        name: "fk_job_posting_contacts_job_postings_posting_id",
                        column: x => x.posting_id,
                        principalTable: "job_postings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_posting_contents",
                columns: table => new
                {
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sheet = table.Column<string>(type: "jsonb", nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    salary = table.Column<string>(type: "text", nullable: true),
                    added_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_posting_contents", x => x.posting_id);
                    table.ForeignKey(
                        name: "fk_job_posting_contents_job_postings_posting_id",
                        column: x => x.posting_id,
                        principalTable: "job_postings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_posting_fingerprints",
                columns: table => new
                {
                    fingerprint = table.Column<string>(type: "text", nullable: false),
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_posting_fingerprints", x => x.fingerprint);
                    table.ForeignKey(
                        name: "fk_job_posting_fingerprints_job_postings_posting_id",
                        column: x => x.posting_id,
                        principalTable: "job_postings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "source_page_readings",
                columns: table => new
                {
                    page_id = table.Column<Guid>(type: "uuid", nullable: false),
                    night = table.Column<DateOnly>(type: "date", nullable: false),
                    list_hash = table.Column<string>(type: "text", nullable: false),
                    content_hash = table.Column<string>(type: "text", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 50, nullable: true),
                    posting_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_source_page_readings", x => new { x.page_id, x.night });
                    table.CheckConstraint("ck_source_page_readings_outcome", "outcome IN ('kept','money','not_an_offer','abroad','undated','failed','removed')");
                    table.ForeignKey(
                        name: "fk_source_page_readings_job_postings_posting_id",
                        column: x => x.posting_id,
                        principalTable: "job_postings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_source_page_readings_source_pages_page_id",
                        column: x => x.page_id,
                        principalTable: "source_pages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "source_reading_completed_steps",
                columns: table => new
                {
                    reading_id = table.Column<Guid>(type: "uuid", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", maxLength: 50, nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_source_reading_completed_steps", x => x.reading_id);
                    table.CheckConstraint("ck_source_reading_completed_steps_outcome", "outcome IN ('done','failed','refused','cut')");
                    table.ForeignKey(
                        name: "fk_source_reading_completed_steps_source_readings_reading_id",
                        column: x => x.reading_id,
                        principalTable: "source_readings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "source_reading_counts",
                columns: table => new
                {
                    reading_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_source_reading_counts", x => new { x.reading_id, x.kind });
                    table.CheckConstraint("ck_source_reading_counts_kind", "kind IN ('listed','added','updated','removed','duplicate','money','waiting','failed','given_up')");
                    table.CheckConstraint("ck_source_reading_counts_number", "number >= 0");
                    table.ForeignKey(
                        name: "fk_source_reading_counts_source_readings_reading_id",
                        column: x => x.reading_id,
                        principalTable: "source_readings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls",
                sql: "action IN ('cv.rewrite','cv.transcribe','cv.read','cv.compose','cv.improve','cv.job_choices','cv.offer_grid','cv.offer_judge','cv.review','cv.rank_offers','cv.tailor_profile','cv.tailor_experiences','cv.tailor_skills','cv.tailor_check','cv.translate','cv.letter','cv.message','portfolio.describe','offer.read','photo.retouch','posting.read','trade.classify')");

            migrationBuilder.CreateIndex(
                name: "ix_job_posting_contents_added_on",
                table: "job_posting_contents",
                column: "added_on");

            migrationBuilder.CreateIndex(
                name: "ix_job_posting_fingerprints_posting",
                table: "job_posting_fingerprints",
                column: "posting_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_country_posted",
                table: "job_postings",
                columns: new[] { "country_code", "posted_on" },
                descending: new[] { false, true })
                .Annotation("Npgsql:IndexNullSortOrder", new[] { NullSortOrder.NullsLast, NullSortOrder.NullsLast });

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_visible_until",
                table: "job_postings",
                column: "visible_until");

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_words",
                table: "job_postings",
                column: "search_words")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_source_page_readings_posting",
                table: "source_page_readings",
                column: "posting_id");

            migrationBuilder.CreateIndex(
                name: "ux_source_pages_source_url",
                table: "source_pages",
                columns: new[] { "source_id", "url" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_source_readings_night",
                table: "source_readings",
                column: "night");

            migrationBuilder.CreateIndex(
                name: "ux_source_readings_source_night",
                table: "source_readings",
                columns: new[] { "source_id", "night" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_posting_contacts");

            migrationBuilder.DropTable(
                name: "job_posting_contents");

            migrationBuilder.DropTable(
                name: "job_posting_fingerprints");

            migrationBuilder.DropTable(
                name: "removed_postings");

            migrationBuilder.DropTable(
                name: "source_page_readings");

            migrationBuilder.DropTable(
                name: "source_reading_completed_steps");

            migrationBuilder.DropTable(
                name: "source_reading_counts");

            migrationBuilder.DropTable(
                name: "job_postings");

            migrationBuilder.DropTable(
                name: "source_pages");

            migrationBuilder.DropTable(
                name: "source_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_calls_action",
                table: "ai_calls",
                sql: "action IN ('cv.rewrite','cv.transcribe','cv.read','cv.compose','cv.improve','cv.job_choices','cv.offer_grid','cv.offer_judge','cv.review','cv.rank_offers','cv.tailor_profile','cv.tailor_experiences','cv.tailor_skills','cv.tailor_check','cv.translate','cv.letter','cv.message','portfolio.describe','offer.read','photo.retouch','posting.read')");
        }
    }
}