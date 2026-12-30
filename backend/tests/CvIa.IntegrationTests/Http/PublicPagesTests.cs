using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

using UglyToad.PdfPig;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-100 en E2E : ouvrir la page publique d'un CV, la lire sans compte, choisir ce qu'elle montre, la fermer.</summary>
public sealed class PublicPagesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly string[] Private = ["1998", "Camerounaise", "single", "Mbarga", "677000000", "paul@exemple.test", "userId"];

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() =>
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero));

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC100_a_visitor_reads_the_page_without_the_private_information()
    {
        var access = await _api.SignUpWithGlobalCv();
        var token = await Open(access, showsPhone: false);

        using var response = await _api.Send(null, HttpMethod.Get, $"/api/v1/public/{token}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")), StringComparison.Ordinal);
        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Awa Ngono", page, StringComparison.Ordinal);
        Assert.Contains("awa@exemple.test", page, StringComparison.Ordinal);
        Assert.DoesNotContain("699112233", page, StringComparison.Ordinal);
        Assert.All(Private, secret => Assert.DoesNotContain(secret, page, StringComparison.Ordinal));

        var pdf = PdfText(await _api.Download(null, $"/api/v1/public/{token}/document.pdf", "application/pdf"));
        Assert.Contains("Ngono", pdf, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("699112233", pdf.Replace(" ", "", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.All(Private, secret => Assert.DoesNotContain(secret, pdf, StringComparison.Ordinal));
    }

    [Fact]
    public async Task UC100_R1_a_page_has_one_link_and_its_owner_chooses_the_phone()
    {
        var access = await _api.SignUpWithGlobalCv();
        var token = await Open(access, showsPhone: false);

        Assert.Equal(token, await Open(access, showsPhone: true));

        var links = await _api.Read(access, "/api/v1/me/public-links");
        var link = Assert.Single(links.EnumerateArray().ToList());
        Assert.Equal((token, "cv", true), (link.GetProperty("token").GetString(), link.GetProperty("kind").GetString(), link.GetProperty("showsPhone").GetBoolean()));
        var page = await _api.Read(null, $"/api/v1/public/{token}");
        Assert.Equal("699112233", page.GetProperty("cv").GetProperty("document").GetProperty("identity").GetProperty("phone").GetString());
    }

    [Fact]
    public async Task UC100_R4_a_closed_link_an_unknown_token_and_a_closed_account_answer_the_same()
    {
        var access = await _api.SignUpWithGlobalCv();
        var token = await Open(access, showsPhone: false);
        var id = (await _api.Read(access, "/api/v1/me/public-links"))[0].GetProperty("id").GetGuid();
        await Gone(new string('a', 22));

        // Le compte demande sa suppression : la page disparaît tout de suite, sans attendre les 30 jours.
        await _api.Sql("INSERT INTO user_deletions (user_id, requested_at, confirmed_by) SELECT id, '2026-12-25T09:00:00Z', 'sms' FROM users");
        await Gone(token);
        await _api.Sql("DELETE FROM user_deletions");
        await _api.Read(null, $"/api/v1/public/{token}");

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"/api/v1/me/public-links/{id}");
        await Gone(token);
        Assert.Equal(0, (await _api.Read(access, "/api/v1/me/public-links")).GetArrayLength());

        // Rouvrir la page donne une autre adresse : l'ancienne ne sert plus.
        Assert.NotEqual(token, await Open(access, showsPhone: false));
        await Gone(token);
    }

    [Fact]
    public async Task UC100_R5_deleting_the_global_cv_closes_its_page()
    {
        var access = await _api.SignUpWithGlobalCv();
        var token = await Open(access, showsPhone: false);

        using var deleted = await _api.Send(access, HttpMethod.Delete, "/api/v1/me/cv");
        Assert.True(deleted.IsSuccessStatusCode);
        await _api.Relay();

        await Gone(token);
        Assert.Equal(0, (await _api.Read(access, "/api/v1/me/public-links")).GetArrayLength());
    }

    [Fact]
    public async Task UC100_only_the_owner_opens_reads_and_closes_a_link()
    {
        var owner = await _api.SignUpWithGlobalCv();
        await Open(owner, showsPhone: false);
        var id = (await _api.Read(owner, "/api/v1/me/public-links"))[0].GetProperty("id").GetGuid();
        var stranger = await _api.SignUpWithGlobalCv("698765432");

        Assert.Equal(0, (await _api.Read(stranger, "/api/v1/me/public-links")).GetArrayLength());
        await _api.Refused(HttpStatusCode.NotFound, "PUBLIC_LINK_NOT_FOUND", stranger, HttpMethod.Delete, $"/api/v1/me/public-links/{id}");
        // L'id du lien d'un autre compte : 409, et rien ne change chez son propriétaire.
        await _api.Expect(HttpStatusCode.Conflict, stranger, HttpMethod.Put, $"/api/v1/me/public-links/{id}", new { kind = "cv", showsPhone = true });
        Assert.False((await _api.Read(owner, "/api/v1/me/public-links"))[0].GetProperty("showsPhone").GetBoolean());
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Get, "/api/v1/me/public-links");
    }

    [Fact]
    public async Task UC100_a_page_that_does_not_exist_has_no_link()
    {
        var access = await _api.SignUp();

        await _api.Refused(HttpStatusCode.NotFound, "GLOBAL_CV_NOT_FOUND", access, HttpMethod.Put, Link(), new { kind = "cv", showsPhone = false });
        await _api.Refused(HttpStatusCode.NotFound, "TAILORED_CV_NOT_FOUND", access, HttpMethod.Put, Link(),
            new { kind = "cv", tailoredCvId = Guid.CreateVersion7(), showsPhone = false });
        await _api.Expect(HttpStatusCode.BadRequest, access, HttpMethod.Put, Link(), new { kind = "compte", showsPhone = false });

        // UC-110 : le portfolio n'a plus de lien secret, il a son site.
        var withCv = await _api.SignUpWithGlobalCv("698765432");
        await _api.Expect(HttpStatusCode.BadRequest, withCv, HttpMethod.Put, Link(), new { kind = "portfolio", showsPhone = false });
    }

    private static string Link() => $"/api/v1/me/public-links/{Guid.CreateVersion7()}";

    private async Task<string> Open(string access, bool showsPhone)
    {
        var link = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, Link(), new { kind = "cv", showsPhone });
        var token = link.GetProperty("token").GetString()!;
        Assert.Equal(22, token.Length);
        return token;
    }

    private async Task Gone(string token)
    {
        foreach (var part in new[] { "", "/document.pdf", "/photo" })
        {
            await _api.Refused(HttpStatusCode.NotFound, "PUBLIC_LINK_NOT_FOUND", null, HttpMethod.Get, $"/api/v1/public/{token}{part}");
        }
    }

    private static string PdfText(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return string.Join("\n", document.GetPages().Select(page => string.Join(" ", page.GetWords().Select(word => word.Text))));
    }
}