using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional
#pragma warning disable CA1861 // Des tableaux générés, lus une seule fois

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <summary>
    /// UC-115 R2 : la Côte d'Ivoire, le Sénégal, le Bénin et le Burkina Faso prêts à recharger, moyens de paiement fermés. Les noms des packs et
    /// le pack mis en avant sont ceux du Cameroun, posés en SQL comme dans <c>AdminPacksAndMethods</c>.
    /// </summary>
    public partial class PreparedCfaCountries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_methods_method",
                table: "payment_methods");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_collections_method",
                table: "payment_collections");

            migrationBuilder.InsertData(
                table: "billing_countries",
                columns: new[] { "country_code", "currency", "featured_pack_id", "version", "welcome_bonus_credits" },
                values: new object[,]
                {
                    { "CI", "XOF", null, 0, 5 },
                    { "SN", "XOF", null, 0, 5 }
                });

            migrationBuilder.InsertData(
                table: "countries",
                columns: new[] { "code", "default_language", "dial_code", "is_active", "national_number_length", "otp_channels", "version" },
                values: new object[,]
                {
                    { "BF", "fr", "226", false, (short)8, new[] { "whatsapp" }, 0 },
                    { "BJ", "fr", "229", false, (short)10, new[] { "whatsapp" }, 0 }
                });

            migrationBuilder.InsertData(
                table: "usd_exchange_rates",
                columns: new[] { "currency", "minor_per_usd", "set_at", "version" },
                values: new object[] { "XOF", 600L, new DateTimeOffset(new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0 });

            migrationBuilder.InsertData(
                table: "billing_countries",
                columns: new[] { "country_code", "currency", "featured_pack_id", "version", "welcome_bonus_credits" },
                values: new object[,]
                {
                    { "BF", "XOF", null, 0, 5 },
                    { "BJ", "XOF", null, 0, 5 }
                });

            migrationBuilder.InsertData(
                table: "credit_packs",
                columns: new[] { "id", "country_code", "credits", "is_on_sale", "position", "price_minor" },
                values: new object[,]
                {
                    { new Guid("0193f2c0-0000-7000-8000-000000000101"), "CI", 10, true, (short)1, 1000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000102"), "CI", 30, true, (short)2, 2500L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000103"), "CI", 70, true, (short)3, 5000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000201"), "SN", 10, true, (short)1, 1000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000202"), "SN", 30, true, (short)2, 2500L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000203"), "SN", 70, true, (short)3, 5000L }
                });

            migrationBuilder.InsertData(
                table: "document_countries",
                columns: new[] { "country_code", "default_format" },
                values: new object[,]
                {
                    { "BF", "africa_fr" },
                    { "BJ", "africa_fr" }
                });

            migrationBuilder.InsertData(
                table: "payment_methods",
                columns: new[] { "country_code", "method", "is_open", "position", "provider" },
                values: new object[,]
                {
                    { "CI", "moov_money", false, (short)4, "notchpay" },
                    { "CI", "mtn_momo", false, (short)2, "notchpay" },
                    { "CI", "orange_money", false, (short)1, "notchpay" },
                    { "CI", "wave", false, (short)3, "notchpay" },
                    { "SN", "free_money", false, (short)2, "notchpay" },
                    { "SN", "orange_money", false, (short)1, "notchpay" }
                });

            migrationBuilder.InsertData(
                table: "credit_packs",
                columns: new[] { "id", "country_code", "credits", "is_on_sale", "position", "price_minor" },
                values: new object[,]
                {
                    { new Guid("0193f2c0-0000-7000-8000-000000000301"), "BJ", 10, true, (short)1, 1000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000302"), "BJ", 30, true, (short)2, 2500L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000303"), "BJ", 70, true, (short)3, 5000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000401"), "BF", 10, true, (short)1, 1000L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000402"), "BF", 30, true, (short)2, 2500L },
                    { new Guid("0193f2c0-0000-7000-8000-000000000403"), "BF", 70, true, (short)3, 5000L }
                });

            migrationBuilder.InsertData(
                table: "document_country_templates",
                columns: new[] { "country_code", "template", "position" },
                values: new object[,]
                {
                    { "BF", "classic", (short)1 },
                    { "BF", "compact", (short)3 },
                    { "BF", "elegant", (short)4 },
                    { "BF", "modern", (short)2 },
                    { "BJ", "classic", (short)1 },
                    { "BJ", "compact", (short)3 },
                    { "BJ", "elegant", (short)4 },
                    { "BJ", "modern", (short)2 }
                });

            migrationBuilder.InsertData(
                table: "payment_methods",
                columns: new[] { "country_code", "method", "is_open", "position", "provider" },
                values: new object[,]
                {
                    { "BF", "moov_money", false, (short)2, "notchpay" },
                    { "BF", "orange_money", false, (short)1, "notchpay" },
                    { "BJ", "moov_money", false, (short)2, "notchpay" },
                    { "BJ", "mtn_momo", false, (short)1, "notchpay" }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_methods_method",
                table: "payment_methods",
                sql: "method IN ('mtn_momo', 'orange_money', 'moov_money', 'wave', 'free_money')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_collections_method",
                table: "payment_collections",
                sql: "method IN ('mtn_momo', 'orange_money', 'moov_money', 'wave', 'free_money')");

            migrationBuilder.Sql("""
                INSERT INTO credit_pack_names (pack_id, language, name)
                SELECT p.id, n.language, n.name
                FROM credit_packs p
                CROSS JOIN (VALUES (1, 'fr', 'Découverte'), (1, 'en', 'Discovery'), (2, 'fr', 'Standard'), (2, 'en', 'Standard'), (3, 'fr', 'Pro'), (3, 'en', 'Pro'))
                    AS n(position, language, name)
                WHERE p.country_code IN ('CI', 'SN', 'BJ', 'BF') AND p.position = n.position;

                UPDATE billing_countries c
                SET featured_pack_id = p.id
                FROM credit_packs p
                WHERE p.country_code = c.country_code AND p.position = 2 AND c.country_code IN ('CI', 'SN', 'BJ', 'BF');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE billing_countries SET featured_pack_id = NULL WHERE country_code IN ('CI', 'SN', 'BJ', 'BF');");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_methods_method",
                table: "payment_methods");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_collections_method",
                table: "payment_collections");

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000101"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000102"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000103"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000201"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000202"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000203"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000301"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000302"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000303"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000401"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000402"));

            migrationBuilder.DeleteData(
                table: "credit_packs",
                keyColumn: "id",
                keyValue: new Guid("0193f2c0-0000-7000-8000-000000000403"));

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BF", "classic" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BF", "compact" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BF", "elegant" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BF", "modern" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BJ", "classic" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BJ", "compact" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BJ", "elegant" });

            migrationBuilder.DeleteData(
                table: "document_country_templates",
                keyColumns: new[] { "country_code", "template" },
                keyValues: new object[] { "BJ", "modern" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "BF", "moov_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "BF", "orange_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "BJ", "moov_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "BJ", "mtn_momo" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "CI", "moov_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "CI", "mtn_momo" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "CI", "orange_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "CI", "wave" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "SN", "free_money" });

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumns: new[] { "country_code", "method" },
                keyValues: new object[] { "SN", "orange_money" });

            migrationBuilder.DeleteData(
                table: "usd_exchange_rates",
                keyColumn: "currency",
                keyValue: "XOF");

            migrationBuilder.DeleteData(
                table: "billing_countries",
                keyColumn: "country_code",
                keyValue: "BF");

            migrationBuilder.DeleteData(
                table: "billing_countries",
                keyColumn: "country_code",
                keyValue: "BJ");

            migrationBuilder.DeleteData(
                table: "billing_countries",
                keyColumn: "country_code",
                keyValue: "CI");

            migrationBuilder.DeleteData(
                table: "billing_countries",
                keyColumn: "country_code",
                keyValue: "SN");

            migrationBuilder.DeleteData(
                table: "document_countries",
                keyColumn: "country_code",
                keyValue: "BF");

            migrationBuilder.DeleteData(
                table: "document_countries",
                keyColumn: "country_code",
                keyValue: "BJ");

            migrationBuilder.DeleteData(
                table: "countries",
                keyColumn: "code",
                keyValue: "BF");

            migrationBuilder.DeleteData(
                table: "countries",
                keyColumn: "code",
                keyValue: "BJ");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_methods_method",
                table: "payment_methods",
                sql: "method IN ('mtn_momo', 'orange_money')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_collections_method",
                table: "payment_collections",
                sql: "method IN ('mtn_momo', 'orange_money')");
        }
    }
}