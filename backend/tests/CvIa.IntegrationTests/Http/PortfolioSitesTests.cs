using System.Data.Common;
using System.Net;
using System.Text.Json;

using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-110 en E2E : prendre une adresse, mettre son site en ligne, le lire sans compte, le retirer.</summary>
public sealed class PortfolioSitesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Portfolio = "/api/v1/me/portfolio";
    private const string Site = "/api/v1/me/portfolio/site";
    private const string Public = "/api/v1/public/portfolios";

    private static readonly string[] Private =
        ["1998", "Camerounaise", "single", "Mbarga", "677000000", "paul@exemple.test", "userId", "Saisie des factures", "birthDate"];

    private static readonly HttpStatusCode[] OneWinner = [HttpStatusCode.OK, HttpStatusCode.Conflict];

    private static readonly string[] AllSections = ["about", "path", "skills", "links"];

    private readonly BeforeFactsAreRead _beforeFacts = new();
    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() =>
        _api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero),
            services => services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_beforeFacts)));

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC110_S1_a_visitor_reads_the_site_at_the_suggested_address()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = await Project(access);
        var address = (await _api.Read(access, Portfolio)).GetProperty("suggestedAddress").GetString()!;
        Assert.Equal("awa-ngono", address);

        var published = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication(address));
        Assert.Equal((address, true), (published.GetProperty("address").GetString(), published.GetProperty("isOnline").GetBoolean()));
        var mine = (await _api.Read(access, Portfolio)).GetProperty("site");
        Assert.Equal((address, true, false, false), (
            mine.GetProperty("address").GetString(), mine.GetProperty("isOnline").GetBoolean(),
            mine.GetProperty("showsPhone").GetBoolean(), mine.GetProperty("isListed").GetBoolean()));

        using var response = await _api.Send(null, HttpMethod.Get, $"{Public}/{address}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")), StringComparison.Ordinal);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var page = await CandidateApi.Body(response);
        var text = page.GetRawText();
        Assert.All(Private, secret => Assert.DoesNotContain(secret, text, StringComparison.Ordinal));
        Assert.DoesNotContain("699112233", text, StringComparison.Ordinal);
        var identity = page.GetProperty("identity");
        Assert.Equal(("Awa Ngono", "Aide-comptable", "Douala", "", "awa@exemple.test"), (
            identity.GetProperty("fullName").GetString(), identity.GetProperty("headline").GetString(), identity.GetProperty("city").GetString(),
            identity.GetProperty("phone").GetString(), identity.GetProperty("email").GetString()));
        Assert.Equal(("fr", false, false, "mosaique", "lagune", "Aide-comptable", "Aide-comptable depuis 2021."), (
            page.GetProperty("language").GetString(), page.GetProperty("hasPhoto").GetBoolean(), page.GetProperty("isListed").GetBoolean(),
            page.GetProperty("template").GetString(), page.GetProperty("palette").GetString(),
            page.GetProperty("headline").GetString(), page.GetProperty("intro").GetString()));
        Assert.Equal(1, page.GetProperty("experiences").GetArrayLength());
        var project = page.GetProperty("projects")[0];
        Assert.Equal((projectId, "Site du salon", "2025", imageId), (
            project.GetProperty("id").GetGuid(), project.GetProperty("title").GetString(), project.GetProperty("year").GetString(),
            project.GetProperty("images")[0].GetProperty("id").GetGuid()));

        using var image = await _api.Send(null, HttpMethod.Get, $"{Public}/{address}/images/{imageId}");
        Assert.Equal((HttpStatusCode.OK, "image/webp"), (image.StatusCode, image.Content.Headers.ContentType?.MediaType));
        Assert.Contains("noindex", Assert.Single(image.Headers.GetValues("X-Robots-Tag")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC110_R5_R6_the_phone_the_photo_and_search_engines_wait_for_the_candidate()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (_, imageId) = await Project(access);
        using var photo = await _api.Upload(access, "/api/v1/me/cv/photo", "photo", Photo());
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv/layout", new { template = "classic", format = "france", showPhoto = true });

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono", showsPhone: true, isListed: true));

        foreach (var path in new[] { "", "/photo", $"/images/{imageId}" })
        {
            using var response = await _api.Send(null, HttpMethod.Get, $"{Public}/awa-ngono{path}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("X-Robots-Tag"));
        }

        var page = await _api.Read(null, $"{Public}/awa-ngono");
        Assert.Equal(("699112233", true, true), (
            page.GetProperty("identity").GetProperty("phone").GetString(), page.GetProperty("hasPhoto").GetBoolean(),
            page.GetProperty("isListed").GetBoolean()));
    }

    [Fact]
    public async Task UC109_S4_R4_a_hidden_section_is_not_sent_and_every_link_is()
    {
        var access = await _api.SignUpWithGlobalCv();
        await Project(access);
        // Accolades doublées : le SQL passe par un format.
        await _api.Sql("""
            UPDATE global_cvs SET content = jsonb_set(content, '{{links}}', '[{{"url":"https://linkedin.com/in/awa","onCv":false}}]')
            """);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono"));

        var all = await _api.Read(null, $"{Public}/awa-ngono");
        Assert.Equal("linkedin", all.GetProperty("links")[0].GetProperty("site").GetString());

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Portfolio, new
        {
            template = "sommaire",
            palette = "hibiscus",
            hiddenSections = AllSections,
            headline = "Des comptes justes",
            intro = "Un texte à cacher",
        });

        var hidden = await _api.Read(null, $"{Public}/awa-ngono");
        foreach (var list in new[] { "experiences", "educations", "skills", "links" })
        {
            Assert.Equal(0, hidden.GetProperty(list).GetArrayLength());
        }

        Assert.Equal(("", "Des comptes justes", 1), (
            hidden.GetProperty("intro").GetString(), hidden.GetProperty("headline").GetString(), hidden.GetProperty("projects").GetArrayLength()));
        Assert.DoesNotContain("Sotraco", hidden.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC110_S2_R3_an_address_serves_one_account()
    {
        var first = await _api.SignUpWithGlobalCv();
        await Project(first);
        await _api.Expect(HttpStatusCode.OK, first, HttpMethod.Put, Site, Publication("awa-ngono"));
        var second = await _api.SignUpWithGlobalCv("698765432");
        await Project(second);

        await _api.Refused(HttpStatusCode.Conflict, "PORTFOLIO_ADDRESS_TAKEN", second, HttpMethod.Put, Site, Publication("awa-ngono"));
        await _api.Refused(HttpStatusCode.Conflict, "PORTFOLIO_ADDRESS_TAKEN", second, HttpMethod.Put, Site, Publication("admin"));
        Assert.Equal(("awa-ngono", false, "awa-ngono-2"), await Check(second, "awa-ngono"));
        Assert.Equal(("admin", false, ""), await Check(second, "admin"));
        Assert.Equal(("awa-ngono-2", true, "awa-ngono-2"), await Check(second, "awa-ngono-2"));
        Assert.Equal(("Awa Ngono", false, "awa-ngono-2"), await Check(second, "Awa%20Ngono"));
        Assert.Equal(("ab", false, ""), await Check(second, "ab"));
        // La sienne est libre pour lui.
        Assert.Equal(("awa-ngono", true, "awa-ngono"), await Check(first, "awa-ngono"));
        var mine = await _api.Read(second, Portfolio);
        Assert.Equal(("awa-ngono-2", JsonValueKind.Null), (mine.GetProperty("suggestedAddress").GetString(), mine.GetProperty("site").ValueKind));

        foreach (var address in new[] { "ab", "-awa", "awa--ngono", "Awa", new string('a', 41) })
        {
            await _api.Refused(HttpStatusCode.UnprocessableEntity, "PORTFOLIO_ADDRESS_INVALID", second, HttpMethod.Put, Site, Publication(address));
        }

        await _api.Expect(HttpStatusCode.BadRequest, second, HttpMethod.Put, Site, new { address = "awa" });
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Put, Site, Publication("awa"));
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Delete, Site);
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Get, $"{Portfolio}/addresses/awa");

        // Changer d'adresse ferme l'ancienne et la libère.
        await _api.Expect(HttpStatusCode.OK, first, HttpMethod.Put, Site, Publication("awa-comptable"));
        await _api.Expect(HttpStatusCode.NotFound, null, HttpMethod.Get, $"{Public}/awa-ngono");
        await _api.Expect(HttpStatusCode.OK, second, HttpMethod.Put, Site, Publication("awa-ngono"));
    }

    [Fact]
    public async Task UC110_R3_two_accounts_taking_the_same_address_at_once_get_one_site_and_one_conflict()
    {
        var first = await _api.SignUpWithGlobalCv();
        await Project(first);
        var second = await _api.SignUpWithGlobalCv("698765432");
        await Project(second);

        for (var round = 0; round < 10; round++)
        {
            var address = $"meme-adresse-{round}";
            var responses = await Task.WhenAll(
                _api.Send(first, HttpMethod.Put, Site, Publication(address)),
                _api.Send(second, HttpMethod.Put, Site, Publication(address)));

            Assert.Equal(OneWinner, responses.Select(r => r.StatusCode).Order());
            var refused = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal("PORTFOLIO_ADDRESS_TAKEN", (await CandidateApi.Body(refused)).GetProperty("code").GetString());
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task UC110_S6_R4_without_a_project_or_a_cv_there_is_no_site()
    {
        var withoutCv = await _api.SignUp();
        await Project(withoutCv, withImage: false);
        await _api.Refused(HttpStatusCode.Conflict, "PORTFOLIO_NOT_READY", withoutCv, HttpMethod.Put, Site, Publication("awa-ngono"));
        Assert.Equal("", (await _api.Read(withoutCv, Portfolio)).GetProperty("suggestedAddress").GetString());

        var withoutProject = await _api.SignUpWithGlobalCv("698765432");
        await _api.Refused(HttpStatusCode.Conflict, "PORTFOLIO_NOT_READY", withoutProject, HttpMethod.Put, Site, Publication("awa-ngono"));
        Assert.Equal(0, await _api.Db(db => db.PortfolioSites.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC110_S3_R8_an_unknown_a_withdrawn_and_a_closing_account_site_answer_the_same()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = await Project(access);
        using var photo = await _api.Upload(access, "/api/v1/me/cv/photo", "photo", Photo());
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv/layout", new { template = "classic", format = "france", showPhoto = true });
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono", isListed: true));
        var unknown = await Missing("personne", imageId);
        Assert.Equal(unknown, await Missing("Pas%20une%20adresse", imageId));

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Site);
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Site);
        Assert.Equal(unknown, await Missing("awa-ngono", imageId));
        var withdrawn = (await _api.Read(access, Portfolio)).GetProperty("site");
        Assert.Equal(("awa-ngono", false), (withdrawn.GetProperty("address").GetString(), withdrawn.GetProperty("isOnline").GetBoolean()));

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono"));
        await _api.Read(null, $"{Public}/awa-ngono");
        await _api.Sql("INSERT INTO user_deletions (user_id, requested_at, confirmed_by) SELECT id, '2026-12-26T09:00:00Z', 'sms' FROM users");
        Assert.Equal(unknown, await Missing("awa-ngono", imageId));
        await _api.Sql("DELETE FROM user_deletions");

        // Le dernier projet retiré, le site se retire ; un nouveau projet ne le remet pas en ligne tout seul.
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Portfolio}/projects/{projectId}");
        Assert.Equal(unknown, await Missing("awa-ngono", imageId));
        await Project(access);
        Assert.False((await _api.Read(access, Portfolio)).GetProperty("site").GetProperty("isOnline").GetBoolean());
        Assert.Equal(unknown, await Missing("awa-ngono", imageId));

        // Effacer le portfolio retire aussi le site, sans libérer l'adresse.
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono"));
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Portfolio);
        Assert.Equal(unknown, await Missing("awa-ngono", imageId));
        var erased = await _api.Read(access, Portfolio);
        Assert.Equal(("awa-ngono", false), (erased.GetProperty("site").GetProperty("address").GetString(), erased.GetProperty("isSaved").GetBoolean()));
    }

    [Fact]
    public async Task UC110_R7_deleting_the_global_cv_closes_the_site_and_erasing_the_account_frees_the_address()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (_, imageId) = await Project(access);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/portfolio", new
        {
            template = "kiosque",
            palette = "soleil",
            hiddenSections = Array.Empty<string>(),
            headline = "",
            intro = "",
        });
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Site, Publication("awa-ngono"));

        using var deleted = await _api.Send(access, HttpMethod.Delete, "/api/v1/me/cv");
        Assert.True(deleted.IsSuccessStatusCode);
        await Missing("awa-ngono", imageId);
        await _api.Relay();
        Assert.False((await _api.Read(access, Portfolio)).GetProperty("site").GetProperty("isOnline").GetBoolean());

        await _api.Sql("DELETE FROM users");
        Assert.Equal((0, 0, 0), await _api.Db(async db => (
            await db.PortfolioSites.CountAsync(TestContext.Current.CancellationToken),
            await db.PortfolioStyles.CountAsync(TestContext.Current.CancellationToken),
            await db.PortfolioProjectFacts.CountAsync(TestContext.Current.CancellationToken))));
    }

    [Fact]
    public async Task UC110_R4_removing_the_last_project_while_publishing_never_leaves_an_empty_site_online()
    {
        var access = await _api.SignUpWithGlobalCv();

        for (var round = 0; round < 10; round++)
        {
            var (projectId, _) = await Project(access, withImage: false);
            await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Site);

            var responses = await Task.WhenAll(
                _api.Send(access, HttpMethod.Put, Site, Publication("awa-ngono")),
                _api.Send(access, HttpMethod.Delete, $"{Portfolio}/projects/{projectId}"));

            Assert.All(responses, r => Assert.True((int)r.StatusCode < 500));
            var mine = await _api.Read(access, Portfolio);
            Assert.Equal(0, mine.GetProperty("projects").GetArrayLength());
            Assert.True(mine.GetProperty("site").ValueKind == JsonValueKind.Null || !mine.GetProperty("site").GetProperty("isOnline").GetBoolean());
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task UC110_R4_a_project_removed_between_two_reads_of_the_publication_is_refused_and_never_a_server_error()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, _) = await Project(access, withImage: false);
        _beforeFacts.Once = () => _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Portfolio}/projects/{projectId}");

        await _api.Refused(HttpStatusCode.Conflict, "PORTFOLIO_NOT_READY", access, HttpMethod.Put, Site, Publication("awa-ngono"));

        Assert.Null(_beforeFacts.Once);
    }

    [Fact]
    public async Task UC110_the_images_of_one_site_are_not_served_by_another()
    {
        var owner = await _api.SignUpWithGlobalCv();
        var (_, imageId) = await Project(owner);
        await _api.Expect(HttpStatusCode.OK, owner, HttpMethod.Put, Site, Publication("awa-ngono"));
        var other = await _api.SignUpWithGlobalCv("698765432");
        await Project(other);
        await _api.Expect(HttpStatusCode.OK, other, HttpMethod.Put, Site, Publication("autre-site"));

        await _api.Refused(HttpStatusCode.NotFound, "PORTFOLIO_SITE_NOT_FOUND", null, HttpMethod.Get, $"{Public}/autre-site/images/{imageId}");
    }

    /// <summary>La réponse des trois routes, sans le numéro de trace ; toutes les trois doivent être pareilles.</summary>
    private async Task<string> Missing(string address, Guid imageId)
    {
        var answers = new List<string>();
        foreach (var path in new[] { "", "/photo", $"/images/{imageId}" })
        {
            using var response = await _api.Send(null, HttpMethod.Get, $"{Public}/{address}{path}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problem = await CandidateApi.Body(response);
            var body = string.Join(",", problem.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value}"));
            var headers = string.Join(",", response.Headers.Concat(response.Content.Headers)
                .Where(h => h.Key != "Content-Length")
                .OrderBy(h => h.Key, StringComparer.Ordinal)
                .Select(h => $"{h.Key}={string.Join(' ', h.Value)}"));
            answers.Add($"{body}|{headers}");
        }

        var answer = Assert.Single(answers.Distinct());
        Assert.Contains("PORTFOLIO_SITE_NOT_FOUND", answer, StringComparison.Ordinal);
        Assert.Contains("noindex", answer, StringComparison.Ordinal);
        Assert.Contains("no-store", answer, StringComparison.Ordinal);
        return answer;
    }

    private async Task<(string?, bool, string?)> Check(string access, string address)
    {
        var check = await _api.Read(access, $"{Portfolio}/addresses/{address}");
        return (check.GetProperty("address").GetString(), check.GetProperty("isFree").GetBoolean(), check.GetProperty("suggestion").GetString());
    }

    private static object Publication(string address, bool showsPhone = false, bool isListed = false) => new { address, showsPhone, isListed };

    private async Task<(Guid ProjectId, Guid ImageId)> Project(string access, bool withImage = true)
    {
        var (projectId, imageId) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Portfolio}/projects/{projectId}",
            new { title = "Site du salon", role = "Designer", year = "2025", place = "Salon Awa", description = "", links = Array.Empty<string>() });
        if (withImage)
        {
            using var added = await _api.Upload(access, $"{Portfolio}/projects/{projectId}/images/{imageId}", "image", Photo());
            Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        }

        return (projectId, imageId);
    }

    /// <summary>Un vrai JPEG de 400 × 300.</summary>
    private static byte[] Photo()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document => document.Page(page =>
            {
                page.Size(400, 300, Unit.Point);
                page.Content().Background(Colors.Blue.Medium).Text("Salon");
            }))
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Jpeg, RasterDpi = 72 })
            .First();
    }

    /// <summary>Joue une action une seule fois, juste avant la lecture de l'année et du lieu des projets.</summary>
    private sealed class BeforeFactsAreRead : DbCommandInterceptor
    {
        public Func<Task>? Once { get; set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (Once is { } action && command.CommandText.Contains("FROM portfolio_project_facts", StringComparison.Ordinal))
            {
                Once = null;
                await action();
            }

            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}