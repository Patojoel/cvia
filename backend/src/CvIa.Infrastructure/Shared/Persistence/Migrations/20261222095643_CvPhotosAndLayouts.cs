using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CvPhotosAndLayouts : Migration
    {
        // Tableaux constants hors des méthodes (analyseur CA1861) : migration générée, relue et corrigée à la main avant le commit.
        private static readonly string[] CountryCodeAndDefaultFormat = ["country_code", "default_format"];
        private static readonly string[] CountryCodeTemplateAndPosition = ["country_code", "template", "position"];
        private static readonly string[] CountryCodeAndPosition = ["country_code", "position"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cv_layouts",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template = table.Column<string>(type: "text", nullable: false),
                    format = table.Column<string>(type: "text", nullable: false),
                    show_photo = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_layouts", x => x.user_id);
                    table.CheckConstraint("ck_cv_layouts_format", "format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa')");
                    table.CheckConstraint("ck_cv_layouts_template", "template IN ('classic', 'modern', 'compact', 'elegant')");
                    table.ForeignKey(
                        name: "fk_cv_layouts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cv_photos",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_photos", x => x.user_id);
                    table.CheckConstraint("ck_cv_photos_content_type", "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
                    table.CheckConstraint("ck_cv_photos_size", "octet_length(content) <= 2097152");
                    table.ForeignKey(
                        name: "fk_cv_photos_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "document_countries",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    default_format = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_countries", x => x.country_code);
                    table.CheckConstraint("ck_document_countries_default_format", "default_format IN ('africa_fr', 'africa_en', 'france', 'canada', 'usa')");
                    table.ForeignKey(
                        name: "fk_document_countries_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cv_photo_retouches",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    in_use = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_photo_retouches", x => x.user_id);
                    table.CheckConstraint("ck_cv_photo_retouches_content_type", "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
                    table.CheckConstraint("ck_cv_photo_retouches_size", "octet_length(content) <= 2097152");
                    table.ForeignKey(
                        name: "fk_cv_photo_retouches_cv_photos_user_id",
                        column: x => x.user_id,
                        principalTable: "cv_photos",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "document_country_templates",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    template = table.Column<string>(type: "text", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_country_templates", x => new { x.country_code, x.template });
                    table.CheckConstraint("ck_document_country_templates_template", "template IN ('classic', 'modern', 'compact', 'elegant')");
                    table.ForeignKey(
                        name: "fk_document_country_templates_document_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "document_countries",
                        principalColumn: "country_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "document_countries",
                columns: CountryCodeAndDefaultFormat,
                values: new object[,]
                {
                    { "CI", "africa_fr" },
                    { "CM", "africa_fr" },
                    { "GH", "africa_en" },
                    { "NG", "africa_en" },
                    { "SN", "africa_fr" }
                });

            migrationBuilder.InsertData(
                table: "document_country_templates",
                columns: CountryCodeTemplateAndPosition,
                values: new object[,]
                {
                    { "CI", "classic", (short)1 },
                    { "CI", "compact", (short)3 },
                    { "CI", "elegant", (short)4 },
                    { "CI", "modern", (short)2 },
                    { "CM", "classic", (short)1 },
                    { "CM", "compact", (short)3 },
                    { "CM", "elegant", (short)4 },
                    { "CM", "modern", (short)2 },
                    { "GH", "classic", (short)1 },
                    { "GH", "compact", (short)3 },
                    { "GH", "elegant", (short)4 },
                    { "GH", "modern", (short)2 },
                    { "NG", "classic", (short)1 },
                    { "NG", "compact", (short)3 },
                    { "NG", "elegant", (short)4 },
                    { "NG", "modern", (short)2 },
                    { "SN", "classic", (short)1 },
                    { "SN", "compact", (short)3 },
                    { "SN", "elegant", (short)4 },
                    { "SN", "modern", (short)2 }
                });

            migrationBuilder.CreateIndex(
                name: "ux_document_country_templates_position",
                table: "document_country_templates",
                columns: CountryCodeAndPosition,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cv_layouts");

            migrationBuilder.DropTable(
                name: "cv_photo_retouches");

            migrationBuilder.DropTable(
                name: "document_country_templates");

            migrationBuilder.DropTable(
                name: "cv_photos");

            migrationBuilder.DropTable(
                name: "document_countries");
        }
    }
}