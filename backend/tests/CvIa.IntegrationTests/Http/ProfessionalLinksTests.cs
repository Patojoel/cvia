using System.IO.Compression;
using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

using DocumentFormat.OpenXml.Packaging;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

using UglyToad.PdfPig;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-108 en E2E : enregistrer ses liens, les voir sur le CV, le PDF, le Word et la page publique, et sur le CV adapté.</summary>
public sealed class ProfessionalLinksTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string LinkedIn = "https://www.linkedin.com/in/awa-ngono/";
    private const string GitHub = "https://github.com/awa-cachee";

    private static readonly string[] Missions = ["Développer"];
    private static readonly string[] Skills = ["Sage"];
    private static readonly string[] MoreSkills = ["Sage", "Excel"];

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() =>
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero));

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private static object Links => new[] { new { url = LinkedIn, onCv = true }, new { url = GitHub, onCv = false } };

    [Fact]
    public async Task UC108_S1_a_link_switched_on_is_on_the_cv_the_pdf_and_the_word_file()
    {
        var access = await CvWithLinks(Links);

        Assert.Equal([(LinkedIn, true), (GitHub, false)], Read((await _api.Read(access, "/api/v1/me/cv")).GetProperty("document")));

        using var pdf = PdfDocument.Open(await _api.Download(access, $"/api/v1/me/cv/document.pdf?{Layout}", "application/pdf"));
        var page = pdf.GetPages().First();
        Assert.Contains("linkedin.com/in/awa-ngono", page.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("awa-cachee", page.Text, StringComparison.Ordinal);
        Assert.Equal([LinkedIn], page.GetHyperlinks().Select(link => link.Uri).Distinct());

        using var copy = new MemoryStream(await _api.Download(
            access, $"/api/v1/me/cv/document.docx?{Layout}", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        using var docx = WordprocessingDocument.Open(copy, isEditable: false);
        var body = docx.MainDocumentPart!.Document!.Body!.InnerText;
        Assert.Contains("linkedin.com/in/awa-ngono", body, StringComparison.Ordinal);
        Assert.DoesNotContain("awa-cachee", body, StringComparison.Ordinal);
        Assert.Equal(LinkedIn, Assert.Single(docx.MainDocumentPart.HyperlinkRelationships).Uri.AbsoluteUri);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(docx, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UC108_the_export_of_my_data_has_every_link_even_switched_off()
    {
        var access = await CvWithLinks(Links);

        using var archive = new ZipArchive(new MemoryStream(await _api.Download(access, "/api/v1/me/data-export", "application/zip")));
        using var data = new StreamReader(archive.GetEntry("mes-donnees.json")!.Open());
        var text = await data.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Contains(LinkedIn, text, StringComparison.Ordinal);
        Assert.Contains(GitHub, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC108_an_old_screen_that_sends_no_links_does_not_erase_them()
    {
        var access = await CvWithLinks(Links);
        var cv = await _api.Read(access, "/api/v1/me/cv");
        var old = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(cv.GetProperty("document").GetRawText())!;
        old.Remove("links");

        var saved = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv",
            new { version = cv.GetProperty("version").GetInt32(), document = old });
        Assert.Equal(2, Read((await _api.Read(access, "/api/v1/me/cv")).GetProperty("document")).Length);

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv",
            new { version = saved.GetProperty("version").GetInt32(), document = Document(Array.Empty<object>()) });
        Assert.Empty(Read((await _api.Read(access, "/api/v1/me/cv")).GetProperty("document")));
    }

    [Fact]
    public async Task UC108_S4_a_ninth_link_or_an_unsafe_address_is_refused()
    {
        var access = await _api.SignUp();
        var nine = Enumerable.Range(0, 9).Select(i => new { url = $"https://exemple.cm/{i}", onCv = true }).ToArray();

        await _api.Refused(HttpStatusCode.UnprocessableEntity, "CV_DOCUMENT_INVALID", access, HttpMethod.Post, "/api/v1/me/cv",
            new { id = Guid.CreateVersion7(), document = Document(nine) });
        await _api.Refused(HttpStatusCode.UnprocessableEntity, "CV_DOCUMENT_INVALID", access, HttpMethod.Post, "/api/v1/me/cv",
            new { id = Guid.CreateVersion7(), document = Document(new[] { new { url = "javascript:alert(1)", onCv = true } }) });
        await _api.Expect(HttpStatusCode.BadRequest, access, HttpMethod.Post, "/api/v1/me/cv",
            new { id = Guid.CreateVersion7(), document = Document(new[] { new { url = LinkedIn, color = "red" } }) });
    }

    [Fact]
    public async Task UC108_R4_the_public_page_and_its_pdf_never_carry_a_link_switched_off()
    {
        var access = await CvWithLinks(Links);
        var link = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"/api/v1/me/public-links/{Guid.CreateVersion7()}",
            new { kind = "cv", showsPhone = false });
        var token = link.GetProperty("token").GetString();

        var page = await _api.Read(null, $"/api/v1/public/{token}");
        Assert.Equal([(LinkedIn, true)], Read(page.GetProperty("cv").GetProperty("document")));
        Assert.DoesNotContain("awa-cachee", page.GetRawText(), StringComparison.Ordinal);

        using var pdf = PdfDocument.Open(await _api.Download(null, $"/api/v1/public/{token}/document.pdf", "application/pdf"));
        Assert.DoesNotContain("awa-cachee", pdf.GetPages().First().Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC108_S2_S3_the_adapted_cv_shows_what_the_offer_asks_and_says_what_is_missing()
    {
        var access = await CvWithLinks(Links);
        var offerId = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/job-offers", new
        {
            id = offerId,
            text = "Développeuse\nLa société recrute pour ce poste.\n- Merci de joindre votre GitHub et votre profil Behance\n- Livrer avec GitLab CI\nCompétences : Sage",
        });
        Assert.Equal(1, await _api.RunJobs());
        var cvId = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/tailored-cvs",
            new { id = cvId, offerId, language = "fr" }, "tailor-links");
        Assert.Equal(1, await _api.RunJobs());

        var cv = await _api.Read(access, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal("ready", cv.GetProperty("status").GetString() + cv.GetProperty("errorCode").GetRawText().Replace("null", "", StringComparison.Ordinal));
        Assert.Equal([(LinkedIn, true), (GitHub, true)], Read(cv.GetProperty("document")));
        Assert.Equal(["behance"], cv.GetProperty("askedLinks").EnumerateArray().Select(site => site.GetString()!));
        // Le CV global garde son réglage.
        Assert.Equal([(LinkedIn, true), (GitHub, false)], Read((await _api.Read(access, "/api/v1/me/cv")).GetProperty("document")));

        var stranger = await _api.SignUp("698765432");
        await _api.Expect(HttpStatusCode.NotFound, stranger, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}");
    }

    [Fact]
    public async Task UC108_R5_a_request_left_out_of_the_sheet_is_kept_from_the_raw_text_through_a_correction_and_a_cv_update()
    {
        var access = await CvWithLinks(Array.Empty<object>());
        var offerId = Guid.CreateVersion7();
        // Ni mission ni compétence : le lecteur scripté ne met pas cette phrase dans la fiche.
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/job-offers", new
        {
            id = offerId,
            text = "Développeuse\nLa société recrute pour ce poste.\nSuivez-nous sur LinkedIn\n- Développer\nMerci de joindre votre GitHub à votre candidature.\nCompétences : Sage",
        });
        Assert.Equal(1, await _api.RunJobs());
        var offer = await _api.Read(access, $"/api/v1/me/job-offers/{offerId}");
        Assert.DoesNotContain("GitHub", offer.GetProperty("sheet").GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("askedSites", offer.GetRawText(), StringComparison.Ordinal);

        var corrected = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/sheet", new
        {
            version = offer.GetProperty("version").GetInt32(),
            title = "Développeuse senior",
            company = "Acme",
            location = "Douala",
            contractType = "",
            missions = Missions,
            skills = Skills,
            education = "",
            experience = "",
            language = "fr",
        });
        Assert.DoesNotContain("askedSites", corrected.GetRawText(), StringComparison.Ordinal);

        var cvId = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/tailored-cvs",
            new { id = cvId, offerId, language = "fr" }, "tailor-raw");
        Assert.Equal(1, await _api.RunJobs());
        Assert.Equal(["github"], await Asked(access, cvId));

        // UC-067 : le lien ajouté au CV global, même éteint, arrive allumé parce que l'offre le demande.
        var global = await _api.Read(access, "/api/v1/me/cv");
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv",
            new { version = global.GetProperty("version").GetInt32(), document = Document(Links) });
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, "/api/v1/me/tailored-cvs/updates", new { ids = new[] { cvId } });
        var updated = await _api.Read(access, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal([(LinkedIn, true), (GitHub, true)], Read(updated.GetProperty("document")));
        Assert.Empty(await Asked(access, cvId));

        // Éteint à la main : une nouvelle mise à jour ne le rallume pas.
        var document = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(updated.GetProperty("document").GetRawText())!;
        document["links"] = JsonSerializer.SerializeToElement(Links, JsonSerializerOptions.Web);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/document",
            new { version = updated.GetProperty("version").GetInt32(), document });
        global = await _api.Read(access, "/api/v1/me/cv");
        var more = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(global.GetProperty("document").GetRawText())!;
        more["skills"] = JsonSerializer.SerializeToElement(MoreSkills);
        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, "/api/v1/me/cv",
            new { version = global.GetProperty("version").GetInt32(), document = more });
        var again = await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, "/api/v1/me/tailored-cvs/updates", new { ids = new[] { cvId } });
        Assert.Equal(1, again.GetProperty("updated").GetInt32());
        Assert.Equal([(LinkedIn, true), (GitHub, false)], Read((await _api.Read(access, $"/api/v1/me/tailored-cvs/{cvId}")).GetProperty("document")));
    }

    private async Task<string[]> Asked(string access, Guid cvId) =>
        (await _api.Read(access, $"/api/v1/me/tailored-cvs/{cvId}")).GetProperty("askedLinks").EnumerateArray().Select(site => site.GetString()!).ToArray();

    [Fact]
    public async Task UC108_R8_an_import_takes_the_addresses_written_in_the_file()
    {
        var access = await _api.SignUp();
        QuestPDF.Settings.License = LicenseType.Community;
        var file = QuestPDF.Fluent.Document.Create(document => document.Page(page => page.Content().Column(column =>
        {
            column.Item().Text("Awa Ngono");
            column.Item().Text("Comptable");
            column.Item().Text("awa@exemple.cm  linkedin.com/in/awa-ngono");
        }))).GeneratePdf();
        using var sent = await _api.Upload(access, "/api/v1/me/cv/imports", "file", file, HttpMethod.Post, "import-links");
        Assert.Equal(HttpStatusCode.Accepted, sent.StatusCode);
        var jobId = (await CandidateApi.Body(sent)).GetProperty("jobId").GetString();
        Assert.Equal(1, await _api.RunJobs());

        var document = (await _api.Read(access, $"/api/v1/me/cv/imports/{jobId}")).GetProperty("document");
        Assert.Equal([("https://linkedin.com/in/awa-ngono", true)], Read(document));

        // Un écran d'avant UC-108 confirme sans la rubrique : les liens lus restent.
        var old = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(document.GetRawText())!;
        old.Remove("links");
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, $"/api/v1/me/cv/imports/{jobId}/confirm", new { document = old });
        Assert.Single(Read((await _api.Read(access, "/api/v1/me/cv")).GetProperty("document")));
    }

    private const string Layout = "template=classic&format=africa_fr&showPhoto=false&language=fr";

    private static object Document(object links) => new
    {
        identity = new { fullName = "Awa Ngono", headline = "Comptable", city = "Douala", phone = "", email = "awa@exemple.cm" },
        summary = "Comptable à Douala.",
        experiences = new[] { new { title = "Développeuse", company = "Sotraco", city = "Douala", start = "2022", end = "", missions = new[] { "maintenance des sites des clients" } } },
        educations = Array.Empty<object>(),
        skills = new[] { "Sage" },
        languages = Array.Empty<object>(),
        projects = Array.Empty<object>(),
        volunteering = Array.Empty<object>(),
        interests = Array.Empty<object>(),
        links,
    };

    private static (string, bool)[] Read(JsonElement document) =>
        document.GetProperty("links").EnumerateArray().Select(link => (link.GetProperty("url").GetString()!, link.GetProperty("onCv").GetBoolean())).ToArray();

    private async Task<string> CvWithLinks(object links)
    {
        var access = await _api.SignUp();
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, "/api/v1/me/cv", new { id = Guid.CreateVersion7(), document = Document(links) });
        return access;
    }
}