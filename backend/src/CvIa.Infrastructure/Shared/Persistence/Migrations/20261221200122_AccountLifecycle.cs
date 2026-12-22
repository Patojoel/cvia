using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccountLifecycle : Migration
    {
        // CA1861 : les tableaux constants passés aux index sont des champs, pas des tableaux recréés à chaque appel.
        private static readonly string[] UserChangedColumns = ["user_id", "changed_at"];
        private static readonly bool[] UserChangedDescending = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts");

            migrationBuilder.AddColumn<string>(
                name: "purpose",
                table: "one_time_code_contexts",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Les codes déjà émis : ceux qu'un compte connecté a demandés servaient à ajouter un numéro (UC-012), les autres à se connecter.
            migrationBuilder.Sql("""
                UPDATE one_time_code_contexts
                SET purpose = CASE WHEN requested_by_user_id IS NOT NULL THEN 'add_phone_number' ELSE 'sign_in' END;
                """);

            migrationBuilder.CreateTable(
                name: "user_country_changes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_country = table.Column<string>(type: "char(2)", nullable: false),
                    to_country = table.Column<string>(type: "char(2)", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_country_changes", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_country_changes_countries_to_country",
                        column: x => x.to_country,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_country_changes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_deletions",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    confirmed_by = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_deletions", x => x.user_id);
                    table.CheckConstraint("ck_user_deletions_confirmed_by", "confirmed_by IN ('sms','google')");
                    table.ForeignKey(
                        name: "fk_user_deletions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_one_time_code_contexts_purpose",
                table: "one_time_code_contexts",
                sql: "purpose IN ('sign_in','add_phone_number','delete_account')");

            migrationBuilder.CreateIndex(
                name: "ix_user_country_changes_to_country",
                table: "user_country_changes",
                column: "to_country");

            migrationBuilder.CreateIndex(
                name: "ix_user_country_changes_user_changed",
                table: "user_country_changes",
                columns: UserChangedColumns,
                descending: UserChangedDescending);

            migrationBuilder.CreateIndex(
                name: "ix_user_deletions_requested_at",
                table: "user_deletions",
                column: "requested_at");

            migrationBuilder.AddForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts",
                column: "requested_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts");

            migrationBuilder.DropTable(
                name: "user_country_changes");

            migrationBuilder.DropTable(
                name: "user_deletions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_one_time_code_contexts_purpose",
                table: "one_time_code_contexts");

            migrationBuilder.DropColumn(
                name: "purpose",
                table: "one_time_code_contexts");

            migrationBuilder.AddForeignKey(
                name: "fk_one_time_code_contexts_users_requested_by_user_id",
                table: "one_time_code_contexts",
                column: "requested_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}