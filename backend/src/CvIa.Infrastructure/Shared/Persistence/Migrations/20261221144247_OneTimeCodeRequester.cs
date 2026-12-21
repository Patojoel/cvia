using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneTimeCodeRequester : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "requested_by_user_id",
                table: "one_time_code_contexts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_one_time_code_contexts_requested_by",
                table: "one_time_code_contexts",
                column: "requested_by_user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts",
                column: "requested_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts");

            migrationBuilder.DropIndex(
                name: "ix_one_time_code_contexts_requested_by",
                table: "one_time_code_contexts");

            migrationBuilder.DropColumn(
                name: "requested_by_user_id",
                table: "one_time_code_contexts");
        }
    }
}