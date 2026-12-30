using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-109 R8 : ce qui était enregistré avant le site est gardé.</summary>
public sealed class PortfolioSitesMigrationTests(PostgresFixture postgres)
{
    private const string Before = "20261226182949_OtpSendBudgetIndex";
    private const string BeforeModels = "20261228132450_PreparedCfaCountries";

    [Fact]
    public async Task UC109_R8_old_portfolios_keep_their_content_with_their_new_template_and_lose_only_their_secret_link()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var db = NewDatabase();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(Before, cancellationToken);
        string[] old = ["general", "designer", "developer", "architecture", "photo_video", "communication"];
        foreach (var (template, number) in old.Select((template, number) => (template, number)))
        {
            var userId = Guid.CreateVersion7();
            var phone = $"+23761234567{number}";
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO users (id, phone_number, country_code, ui_language, version) VALUES ({userId}, {phone}, 'CM', 'fr', 0)", cancellationToken);
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO portfolios (user_id, template, intro, updated_at, version) VALUES ({userId}, {template}, {template}, now(), 0)", cancellationToken);
            var (linkId, token) = (Guid.CreateVersion7(), new string((char)('a' + number), 22));
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO public_links (id, user_id, token, kind, shows_phone, created_at) VALUES ({linkId}, {userId}, {token}, {(number == 0 ? "cv" : "portfolio")}, false, now())",
                cancellationToken);
        }

        await migrator.MigrateAsync(BeforeModels, cancellationToken);

        var kept = await db.Database.SqlQuery<string>($"""
            SELECT concat_ws(' ', p.intro, p.template, s.palette, s.font, p.headline = '', cardinality(s.hidden_sections) = 0) AS "Value"
            FROM portfolios p JOIN portfolio_styles s ON s.user_id = p.user_id ORDER BY p.intro
            """).ToListAsync(cancellationToken);
        Assert.Equal(
            [
                "architecture chantier chantier affiche t t",
                "communication revue bissap revue t t",
                "designer grille encre affiche t t",
                "developer console lagune nette t t",
                "general atelier terre ronde t t",
                "photo_video pellicule nuit nette t t",
            ],
            kept);
        Assert.Equal(["cv"], await db.Database.SqlQuery<string>($"""SELECT kind AS "Value" FROM public_links""").ToListAsync(cancellationToken));

        await migrator.MigrateAsync(Before, cancellationToken);
        Assert.Equal(
            old.Order(StringComparer.Ordinal),
            await db.Database.SqlQuery<string>($"""SELECT template AS "Value" FROM portfolios ORDER BY template""").ToListAsync(cancellationToken));
    }
    [Fact]
    public async Task UC118_R4_R6_old_choices_become_the_closest_new_ones_and_images_get_their_size()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var db = NewDatabase();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(BeforeModels, cancellationToken);
        (string Template, string Palette, byte[] Image)[] old =
        [
            ("atelier", "terre", Header("VP8 ", 0, 0, 0, 0x9D, 0x01, 0x2A, 0x40, 0x06, 0x84, 0x03)),
            ("chantier", "chantier", Header("VP8L", 0x2F, 0x3F, 0xC6, 0xE0, 0x00, 0, 0, 0, 0, 0)),
            ("console", "lagune", Header("VP8X", 0, 0, 0, 0, 0x3F, 0x06, 0, 0x83, 0x03, 0)),
            ("grille", "encre", [1, 2, 3]),
            ("pellicule", "nuit", Header("AUTRE", 9, 9, 9, 9, 9, 9, 9, 9, 9, 9)),
            ("revue", "bissap", Header("VP8 ", 0, 0, 0, 0x9D, 0x01, 0x2A, 0x20, 0x43, 0x58, 0x82)),
        ];
        foreach (var ((template, palette, image), number) in old.Select((o, number) => (o, number)))
        {
            var (userId, projectId) = (Guid.CreateVersion7(), Guid.CreateVersion7());
            var phone = $"+23761234567{number}";
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO users (id, phone_number, country_code, ui_language, version) VALUES ({userId}, {phone}, 'CM', 'fr', 0);
                INSERT INTO portfolios (user_id, template, headline, intro, updated_at, version) VALUES ({userId}, {template}, '', {template}, now(), 0);
                INSERT INTO portfolio_styles (user_id, palette, font, hidden_sections) VALUES ({userId}, {palette}, 'nette', ARRAY['links']);
                INSERT INTO portfolio_projects (id, user_id, position, title, role, description, links) VALUES ({projectId}, {userId}, 0, 'Projet', '', '', ARRAY[]::text[]);
                INSERT INTO portfolio_images (id, user_id, project_id, position, content) VALUES ({Guid.CreateVersion7()}, {userId}, {projectId}, 0, {image});
                """, cancellationToken);
        }

        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        Assert.Equal(
            [
                "atelier kiosque soleil links 1600 x 900",
                "chantier sommaire soleil links 1600 x 900",
                "console fil lagune links 1600 x 900",
                "grille mosaique craie links 1600 x 1200",
                "pellicule studio nuit links 1600 x 1200",
                "revue sommaire hibiscus links 800 x 600",
            ],
            await db.Database.SqlQuery<string>($"""
                SELECT concat_ws(' ', p.intro, p.template, s.palette, array_to_string(s.hidden_sections, ','), i.width, 'x', i.height) AS "Value"
                FROM portfolios p JOIN portfolio_styles s ON s.user_id = p.user_id JOIN portfolio_images i ON i.user_id = p.user_id ORDER BY p.intro
                """).ToListAsync(cancellationToken));

        await migrator.MigrateAsync(BeforeModels, cancellationToken);
        Assert.Equal(
            ["atelier atelier terre", "chantier revue terre", "console console lagune", "grille grille encre", "pellicule pellicule nuit", "revue revue bissap"],
            await db.Database.SqlQuery<string>($"""
                SELECT concat_ws(' ', p.intro, p.template, s.palette) AS "Value"
                FROM portfolios p JOIN portfolio_styles s ON s.user_id = p.user_id ORDER BY p.intro
                """).ToListAsync(cancellationToken));
    }

    private CvIaDbContext NewDatabase()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(postgres.ConnectionString)
        {
            Database = $"cvia_{Guid.CreateVersion7():N}",
        }.ConnectionString;
        return new CvIaDbContext(new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options);
    }

    /// <summary>Le début d'un fichier WebP : l'en-tête, le nom du morceau, sa longueur, puis ses dix premiers octets.</summary>
    private static byte[] Header(string chunk, params byte[] data) =>
        [.. "RIFF\0\0\0\0WEBP"u8, .. System.Text.Encoding.ASCII.GetBytes(chunk)[..4], 0, 0, 0, 0, .. data];
}