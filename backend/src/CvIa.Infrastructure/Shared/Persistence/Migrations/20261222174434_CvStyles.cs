using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CvStyles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cv_styles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    font = table.Column<string>(type: "text", nullable: false),
                    text_size = table.Column<string>(type: "text", nullable: false),
                    spacing = table.Column<string>(type: "text", nullable: false),
                    photo_shape = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_styles", x => x.user_id);
                    table.CheckConstraint("ck_cv_styles_font", "font IN ('lato', 'inter', 'merriweather', 'source-sans')");
                    table.CheckConstraint("ck_cv_styles_photo_shape", "photo_shape IN ('square', 'round')");
                    table.CheckConstraint("ck_cv_styles_spacing", "spacing IN ('tight', 'normal', 'airy')");
                    table.CheckConstraint("ck_cv_styles_text_size", "text_size IN ('small', 'normal', 'large')");
                    table.ForeignKey(
                        name: "fk_cv_styles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cv_style_colors",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accent = table.Column<string>(type: "char(7)", nullable: true),
                    text_color = table.Column<string>(type: "char(7)", nullable: true),
                    background = table.Column<string>(type: "char(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_style_colors", x => x.user_id);
                    table.CheckConstraint("ck_cv_style_colors_accent", "accent ~ '^#[0-9A-F]{6}$'");
                    table.CheckConstraint("ck_cv_style_colors_background", "background ~ '^#[0-9A-F]{6}$'");
                    table.CheckConstraint("ck_cv_style_colors_text_color", "text_color ~ '^#[0-9A-F]{6}$'");
                    table.ForeignKey(
                        name: "fk_cv_style_colors_cv_styles_user_id",
                        column: x => x.user_id,
                        principalTable: "cv_styles",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cv_style_colors");

            migrationBuilder.DropTable(
                name: "cv_styles");
        }
    }
}