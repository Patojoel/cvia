using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TranslatedCvs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "offer_id",
                table: "tailored_cvs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // La traduction d'un CV global n'a pas d'offre : elle ne peut pas revenir à l'ancienne table.
            migrationBuilder.Sql("DELETE FROM tailored_cvs WHERE offer_id IS NULL;");
            migrationBuilder.AlterColumn<Guid>(
                name: "offer_id",
                table: "tailored_cvs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}