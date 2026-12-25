using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Referrals : Migration
    {
        private static readonly string[] RewardsOfReferrer = ["referrer_id", "rewarded_at"];
        private static readonly string[] ReferralsOfReferrer = ["referrer_id", "referred_at"];
        private static readonly bool[] LatestFirst = [false, true];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_credit_entries_welcome_expires",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.CreateTable(
                name: "referral_codes",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", maxLength: 8, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_referral_codes", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_referral_codes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "referrals",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    referrer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    referred_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_referrals", x => x.user_id);
                    table.CheckConstraint("ck_referrals_not_self", "user_id <> referrer_id");
                    table.ForeignKey(
                        name: "fk_referrals_users_referrer_id",
                        column: x => x.referrer_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_referrals_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "referral_rewards",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    referrer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credits = table.Column<int>(type: "integer", nullable: false),
                    referrer_credits = table.Column<int>(type: "integer", nullable: false),
                    rewarded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_referral_rewards", x => x.user_id);
                    table.CheckConstraint("ck_referral_rewards_credits", "credits > 0 AND referrer_credits >= 0");
                    table.ForeignKey(
                        name: "fk_referral_rewards_referrals_user_id",
                        column: x => x.user_id,
                        principalTable: "referrals",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_credit_entries_offered_expires",
                table: "credit_entries",
                column: "expires_at",
                filter: "expires_at IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'referral_bonus', 'purchase', 'expiry', 'debit', 'refund')");

            migrationBuilder.CreateIndex(
                name: "ux_referral_codes_code",
                table: "referral_codes",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_referral_rewards_referrer",
                table: "referral_rewards",
                columns: RewardsOfReferrer);

            migrationBuilder.CreateIndex(
                name: "ix_referrals_referrer",
                table: "referrals",
                columns: ReferralsOfReferrer,
                descending: LatestFirst);

            // UC-105 R1 : les comptes déjà ouverts reçoivent aussi leur code (8 caractères, sans 0 ni 1 comme les codes tirés par l'API).
            migrationBuilder.Sql("""
                INSERT INTO referral_codes (user_id, code, created_at)
                SELECT id, upper(translate(substr(md5(gen_random_uuid()::text || id::text), 1, 8), '01', 'xy')), now() FROM users;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Les crédits déjà donnés restent dans le grand livre, sous la seule nature de crédits offerts connue avant.
            migrationBuilder.Sql("UPDATE credit_entries SET kind = 'welcome_bonus' WHERE kind = 'referral_bonus';");

            migrationBuilder.DropTable(
                name: "referral_codes");

            migrationBuilder.DropTable(
                name: "referral_rewards");

            migrationBuilder.DropTable(
                name: "referrals");

            migrationBuilder.DropIndex(
                name: "ix_credit_entries_offered_expires",
                table: "credit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries");

            migrationBuilder.CreateIndex(
                name: "ix_credit_entries_welcome_expires",
                table: "credit_entries",
                column: "expires_at",
                filter: "kind = 'welcome_bonus'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_credit_entries_kind",
                table: "credit_entries",
                sql: "kind IN ('welcome_bonus', 'purchase', 'expiry', 'debit', 'refund')");
        }
    }
}