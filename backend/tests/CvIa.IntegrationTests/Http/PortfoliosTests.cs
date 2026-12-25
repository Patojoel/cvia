using System.Net;
using System.Text;

using CvIa.Application.Cv.Ports;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-101 et UC-102 en E2E : le portfolio, ses projets et leurs images, sa page publique, la description écrite pour 1 crédit.</summary>
public sealed class PortfoliosTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Portfolio = "/api/v1/me/portfolio";

    private static readonly string[] NoLinks = [];
    private static readonly string[] SalonLinks = ["https://exemple.test/salon"];

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() =>
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero));

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC101_a_portfolio_is_filled_project_by_project_then_erased()
    {
        var access = await _api.SignUpWithGlobalCv();
        var empty = await _api.Read(access, Portfolio);
        Assert.Equal(("general", false, 0), (empty.GetProperty("template").GetString(), empty.GetProperty("isSaved").GetBoolean(), empty.GetProperty("projects").GetArrayLength()));

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Portfolio, new { template = "designer", intro = "Je dessine des sites." });
        var (first, second) = (await Project(access, "Site du salon"), await Project(access, "Affiche du marché"));
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Portfolio}/projects/{first}",
            new { title = "Site du salon de coiffure", role = "Designer", description = "Écrans et logo.", links = SalonLinks });

        var filled = await _api.Read(access, Portfolio);
        Assert.Equal(("designer", "Je dessine des sites.", true), (
            filled.GetProperty("template").GetString(), filled.GetProperty("intro").GetString(), filled.GetProperty("isSaved").GetBoolean()));
        Assert.Equal(["Site du salon de coiffure", "Affiche du marché"], filled.GetProperty("projects").EnumerateArray().Select(p => p.GetProperty("title").GetString()));

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Portfolio}/projects/{second}");
        Assert.Equal(1, (await _api.Read(access, Portfolio)).GetProperty("projects").GetArrayLength());
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Portfolio);
        Assert.False((await _api.Read(access, Portfolio)).GetProperty("isSaved").GetBoolean());
        Assert.Equal(0, await _api.Db(db => db.PortfolioProjects.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC101_R4_R5_wrong_links_templates_and_images_are_refused()
    {
        var access = await _api.SignUpWithGlobalCv();
        var id = await Project(access, "Site du salon");

        await _api.Refused(HttpStatusCode.UnprocessableEntity, "PORTFOLIO_TEMPLATE_UNKNOWN", access, HttpMethod.Put, Portfolio, new { template = "fancy", intro = "" });
        foreach (var link in new[] { "javascript:alert(1)", "http://exemple.test", "https://127.0.0.1/", "https://moi:secret@exemple.test" })
        {
            await _api.Refused(HttpStatusCode.UnprocessableEntity, "PORTFOLIO_LINK_INVALID", access, HttpMethod.Put, $"{Portfolio}/projects/{id}",
                new { title = "Site", role = "", description = "", links = new[] { link } });
        }

        foreach (var file in new[] { [], Encoding.UTF8.GetBytes("<svg onload=alert(1)>"), Huge() })
        {
            using var refused = await _api.Upload(access, Image(id, Guid.CreateVersion7()), "image", file);
            Assert.Equal((HttpStatusCode.UnprocessableEntity, "PORTFOLIO_IMAGE_INVALID"),
                (refused.StatusCode, (await CandidateApi.Body(refused)).GetProperty("code").GetString()));
        }

        Assert.Equal(0, await _api.Db(db => db.PortfolioImages.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC101_R5_an_image_is_made_again_in_webp_and_keeps_nothing_of_the_file()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = (await Project(access, "Site du salon"), Guid.CreateVersion7());

        using var added = await _api.Upload(access, Image(projectId, imageId), "image", [.. Photo(), .. Encoding.ASCII.GetBytes("GPS=4.05,9.70")]);
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        using var again = await _api.Upload(access, Image(projectId, imageId), "image", Photo());
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);

        var image = await _api.Download(access, $"{Portfolio}/images/{imageId}", "image/webp");
        Assert.Equal("RIFF", Encoding.ASCII.GetString(image[..4]));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(image[8..12]));
        Assert.DoesNotContain("GPS", Encoding.Latin1.GetString(image), StringComparison.Ordinal);
        Assert.Equal(1, await _api.Db(db => db.PortfolioImages.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC100_UC101_the_public_portfolio_shows_its_images_and_no_others()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = (await Project(access, "Site du salon"), Guid.CreateVersion7());
        using var added = await _api.Upload(access, Image(projectId, imageId), "image", Photo());
        var token = await Open(access, "portfolio");
        var cvToken = await Open(access, "cv");

        var page = await _api.Read(null, $"/api/v1/public/{token}");
        Assert.Equal("portfolio", page.GetProperty("kind").GetString());
        var portfolio = page.GetProperty("portfolio");
        Assert.Equal(("Awa Ngono", "Aide-comptable depuis 2021."), (
            portfolio.GetProperty("identity").GetProperty("fullName").GetString(), portfolio.GetProperty("intro").GetString()));
        Assert.DoesNotContain("1998", page.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(imageId, portfolio.GetProperty("projects")[0].GetProperty("imageIds")[0].GetGuid());
        await _api.Download(null, $"/api/v1/public/{token}/images/{imageId}", "image/webp");

        // Le lien du CV n'ouvre pas les images du portfolio, et celui d'un autre candidat non plus.
        await _api.Expect(HttpStatusCode.NotFound, null, HttpMethod.Get, $"/api/v1/public/{cvToken}/images/{imageId}");
        var other = await _api.SignUpWithGlobalCv("698765432");
        await Project(other, "Autre site");
        await _api.Expect(HttpStatusCode.NotFound, null, HttpMethod.Get, $"/api/v1/public/{await Open(other, "portfolio")}/images/{imageId}");

        // Un portfolio n'a pas de PDF ; vidé de ses projets, il n'a plus de page.
        await _api.Expect(HttpStatusCode.NotFound, null, HttpMethod.Get, $"/api/v1/public/{token}/document.pdf");
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Portfolio}/projects/{projectId}");
        await _api.Refused(HttpStatusCode.NotFound, "PUBLIC_LINK_NOT_FOUND", null, HttpMethod.Get, $"/api/v1/public/{token}");
    }

    [Fact]
    public async Task UC100_UC101_an_erased_portfolio_closes_its_page_its_photo_and_its_link()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = (await Project(access, "Site du salon"), Guid.CreateVersion7());
        using var added = await _api.Upload(access, Image(projectId, imageId), "image", Photo());
        using var photo = await _api.Upload(access, "/api/v1/me/cv/photo", "photo", Photo());
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv/layout", new { template = "classic", format = "france", showPhoto = true });
        await Describe(access, Guid.CreateVersion7());
        var page = $"/api/v1/public/{await Open(access, "portfolio")}";
        await _api.Download(null, $"{page}/photo", "image/jpeg");

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, Portfolio);

        foreach (var path in new[] { page, $"{page}/photo", $"{page}/images/{imageId}" })
        {
            await _api.Refused(HttpStatusCode.NotFound, "PUBLIC_LINK_NOT_FOUND", null, HttpMethod.Get, path);
        }

        await _api.Relay();
        Assert.Equal(0, await _api.Db(db => db.PublicLinks.CountAsync(TestContext.Current.CancellationToken)));
        Assert.Equal(0, await _api.Db(db => db.ProjectDescriptions.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task UC101_a_stranger_changes_and_reads_nothing()
    {
        var owner = await _api.SignUpWithGlobalCv();
        var (projectId, imageId) = (await Project(owner, "Site du salon"), Guid.CreateVersion7());
        using var added = await _api.Upload(owner, Image(projectId, imageId), "image", Photo());
        var stranger = await _api.SignUpWithGlobalCv("698765432");
        await Project(stranger, "Mon projet");

        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Get, $"{Portfolio}/images/{imageId}");
        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Delete, $"{Portfolio}/projects/{projectId}");
        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Delete, Image(projectId, imageId));
        using var intruder = await _api.Upload(stranger, Image(projectId, Guid.CreateVersion7()), "image", Photo());
        Assert.Equal(HttpStatusCode.NotFound, intruder.StatusCode);
        await _api.Expect(HttpStatusCode.Conflict, stranger, HttpMethod.Put, $"{Portfolio}/projects/{projectId}",
            new { title = "Volé", role = "", description = "", links = NoLinks });

        var kept = Assert.Single((await _api.Read(owner, Portfolio)).GetProperty("projects").EnumerateArray().ToList());
        Assert.Equal("Site du salon", kept.GetProperty("title").GetString());
    }

    [Fact]
    public async Task UC102_a_description_costs_1_credit_and_is_only_proposed()
    {
        var access = await _api.SignUpWithGlobalCv();
        await Project(access, "Site du salon");
        var (id, balance) = (Guid.CreateVersion7(), await _api.Balance(access));

        var requested = await Describe(access, id);
        var again = await Describe(access, id);
        Assert.Equal(requested.GetProperty("jobId").GetGuid(), again.GetProperty("jobId").GetGuid());
        Assert.Equal("writing", (await _api.Read(access, $"{Portfolio}/descriptions/{id}")).GetProperty("status").GetString());
        Assert.Equal(1, await _api.RunJobs());

        var description = await _api.Read(access, $"{Portfolio}/descriptions/{id}");
        Assert.Equal("ready", description.GetProperty("status").GetString());
        Assert.Contains("Figma", description.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Equal(balance - 1, await _api.Balance(access));
        Assert.Equal("", (await _api.Read(access, Portfolio)).GetProperty("projects")[0].GetProperty("description").GetString());

        var stranger = await _api.SignUpWithGlobalCv("698765432");
        await _api.Refused(HttpStatusCode.NotFound, "PROJECT_DESCRIPTION_NOT_FOUND", stranger, HttpMethod.Get, $"{Portfolio}/descriptions/{id}");
    }

    [Fact]
    public async Task UC102_a_failed_description_gives_the_credit_back()
    {
        var access = await _api.SignUpWithGlobalCv();
        var (id, balance) = (Guid.CreateVersion7(), await _api.Balance(access));
        _api.BreakAssistant(nameof(ICvAssistant.DescribeProject));

        await Describe(access, id);
        await _api.RunJobs();

        Assert.Equal("failed", (await _api.Read(access, $"{Portfolio}/descriptions/{id}")).GetProperty("status").GetString());
        Assert.Equal(balance, await _api.Balance(access));
    }

    private Task<System.Text.Json.JsonElement> Describe(string access, Guid id) => _api.Expect(
        HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Portfolio}/descriptions",
        new
        {
            id,
            title = "Site du salon",
            role = "Designer",
            language = "fr",
            notes = "Site de réservation pour un salon de coiffure. J'ai dessiné les écrans sur Figma.",
        },
        $"describe-{id}");

    private async Task<Guid> Project(string access, string title)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Portfolio}/projects/{id}", new { title, role = "", description = "", links = NoLinks });
        return id;
    }

    private async Task<string> Open(string access, string kind) => (await _api.Expect(
        HttpStatusCode.OK, access, HttpMethod.Put, $"/api/v1/me/public-links/{Guid.CreateVersion7()}", new { kind, showsPhone = false }))
        .GetProperty("token").GetString()!;

    private static string Image(Guid projectId, Guid imageId) => $"{Portfolio}/projects/{projectId}/images/{imageId}";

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

    /// <summary>Un PNG de quelques octets qui annonce 60 000 × 60 000 pixels.</summary>
    private static byte[] Huge() =>
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0xEA, 0x60, 0, 0, 0xEA, 0x60, 8, 2, 0, 0, 0, 0, 0, 0, 0,
    ];
}