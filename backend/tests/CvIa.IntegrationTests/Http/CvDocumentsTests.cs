using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using DocumentFormat.OpenXml.Packaging;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

using UglyToad.PdfPig;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-040 à UC-046 en E2E : photo, modèle et format, PDF, Word et aperçu, retouche payée. Le worker est arrêté : le test lance lui-même
/// les tâches (<see cref="AiJobRunner.RunOnce"/>), avec le retoucheur scripté qui rend la photo telle quelle.
/// </summary>
public sealed class CvDocumentsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    // Un vrai PNG 64 × 64, d'une seule couleur.
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAIAAAAlC+aJAAAAQklEQVR4nO3PQQ0AIBDAsIF/z4cMeiyHhbYA4F9n+wMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADwqgGq8wAB4F0sBAAAAABJRU5ErkJggg==");

    private const string DraftJson = """
        {"document":{"identity":{"fullName":"Awa Ngono","headline":"Assistante comptable","city":"Douala","phone":"","email":""},
        "summary":"Assistante comptable depuis 2022.","experiences":[{"title":"Aide-comptable","company":"Sotraco","city":"Douala","start":"2022-01","end":"",
        "missions":["je faisais la saisie des factures"]}],"educations":[],"skills":["Sage"],
        "languages":[{"name":"Anglais","level":"Courant"}],"projects":[],"volunteering":[],"interests":[]},"step":"skills"}
        """;

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IHostedService>();
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC041_UC045_the_layout_starts_from_the_country_and_is_remembered()
    {
        var access = await SignUp();

        using var initial = await Send(access, HttpMethod.Get, "/api/v1/me/cv/layout");
        var layout = await Body(initial);
        Assert.Equal("classic", layout.GetProperty("template").GetString());
        Assert.Equal("africa_fr", layout.GetProperty("format").GetString());
        Assert.Equal("africa_fr", layout.GetProperty("suggestedFormat").GetString());
        Assert.True(layout.GetProperty("showPhoto").GetBoolean());
        Assert.False(layout.GetProperty("isSaved").GetBoolean());
        Assert.Equal(["classic", "modern", "compact", "elegant"], Strings(layout.GetProperty("templates")));
        Assert.Equal(6, layout.GetProperty("formats").GetArrayLength());

        using var saved = await Send(access, HttpMethod.Put, "/api/v1/me/cv/layout", """{"template":"modern","format":"canada","showPhoto":false}""");
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        using var after = await Send(access, HttpMethod.Get, "/api/v1/me/cv/layout");
        var remembered = await Body(after);
        Assert.Equal("modern", remembered.GetProperty("template").GetString());
        Assert.Equal("canada", remembered.GetProperty("format").GetString());
        Assert.False(remembered.GetProperty("showPhoto").GetBoolean());
        Assert.True(remembered.GetProperty("isSaved").GetBoolean());
    }

    [Fact]
    public async Task UC041_an_unknown_template_or_format_is_refused()
    {
        var access = await SignUp();

        using var template = await Send(access, HttpMethod.Put, "/api/v1/me/cv/layout", """{"template":"fancy","format":"france","showPhoto":true}""");
        using var format = await Send(access, HttpMethod.Put, "/api/v1/me/cv/layout", """{"template":"classic","format":"mars","showPhoto":true}""");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, template.StatusCode);
        Assert.Equal("CV_TEMPLATE_NOT_AVAILABLE", (await Body(template)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, format.StatusCode);
        Assert.Equal("CV_FORMAT_UNKNOWN", (await Body(format)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC042_without_a_global_cv_there_is_nothing_to_download()
    {
        var access = await SignUp();

        using var pdf = await Send(access, HttpMethod.Get, Document("pdf", "classic", "africa_fr", "fr"));
        using var language = await Send(access, HttpMethod.Get, Document("pdf", "classic", "africa_fr", "de"));

        Assert.Equal(HttpStatusCode.NotFound, pdf.StatusCode);
        Assert.Equal("GLOBAL_CV_NOT_FOUND", (await Body(pdf)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, language.StatusCode);
    }

    [Fact]
    public async Task UC042_R6_every_template_gives_a_light_pdf_with_selectable_text_in_the_chosen_language()
    {
        var access = await GlobalCv();
        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);

        foreach (var template in new[] { "classic", "modern", "compact", "elegant" })
        {
            using var pdf = await Send(access, HttpMethod.Get, Document("pdf", template, "africa_fr", "fr"));
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
            Assert.Equal("Awa_Ngono_CV.pdf", pdf.Content.Headers.ContentDisposition?.FileNameStar ?? pdf.Content.Headers.ContentDisposition?.FileName);
            Assert.Contains("no-store", pdf.Headers.CacheControl?.ToString() ?? "", StringComparison.Ordinal);
            var bytes = await pdf.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
            Assert.InRange(bytes.Length, 1, 500 * 1024);
            var text = PdfText(bytes);
            Assert.Contains("Awa Ngono", text, StringComparison.Ordinal);
            Assert.Contains("EXPÉRIENCE PROFESSIONNELLE", text, StringComparison.Ordinal);
        }

        using var english = await Send(access, HttpMethod.Get, Document("pdf", "classic", "usa", "en"));
        var englishText = PdfText(await english.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Contains("WORK EXPERIENCE", englishText, StringComparison.Ordinal);
        Assert.Contains("present", englishText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC099_the_europass_cv_follows_the_european_order_in_pdf_and_in_word()
    {
        var access = await GlobalCv();
        using var saved = await Send(access, HttpMethod.Put, "/api/v1/me/cv/layout", """{"template":"classic","format":"europass","showPhoto":false}""");
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        foreach (var template in new[] { "classic", "modern", "compact", "elegant" })
        {
            using var pdf = await Send(access, HttpMethod.Get, Document("pdf", template, "europass", "fr"));
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            Assert.Contains("À PROPOS DE MOI", PdfText(await pdf.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)), StringComparison.Ordinal);
        }

        using var word = await Send(access, HttpMethod.Get, Document("docx", "classic", "europass", "fr"));
        Assert.Equal(HttpStatusCode.OK, word.StatusCode);
        using var copy = new MemoryStream(await word.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        using var docx = WordprocessingDocument.Open(copy, isEditable: false);
        var text = docx.MainDocumentPart!.Document!.Body!.InnerText;
        string[] order = ["À PROPOS DE MOI", "EXPÉRIENCE PROFESSIONNELLE", "COMPÉTENCES LINGUISTIQUES", "COMPÉTENCES"];
        var positions = order.Select((title, index) => index < 3 ? text.IndexOf(title, StringComparison.Ordinal) : text.LastIndexOf(title, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task UC041_UC043_the_preview_is_a_png_and_the_word_file_opens_with_the_cv_text()
    {
        var access = await GlobalCv();

        using var preview = await Send(access, HttpMethod.Get, Document("preview", "elegant", "france", "fr"));
        using var word = await Send(access, HttpMethod.Get, Document("docx", "classic", "africa_fr", "fr"));

        Assert.Equal("image/png", preview.Content.Headers.ContentType?.MediaType);
        var png = await preview.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], png[..4]);

        Assert.Equal(HttpStatusCode.OK, word.StatusCode);
        await using var stream = await word.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, TestContext.Current.CancellationToken);
        using var docx = WordprocessingDocument.Open(copy, isEditable: false);
        var text = docx.MainDocumentPart!.Document!.Body!.InnerText;
        Assert.Contains("Awa Ngono", text, StringComparison.Ordinal);
        Assert.Contains("EXPÉRIENCE PROFESSIONNELLE", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC040_a_photo_is_sent_read_and_removed_and_a_file_that_is_not_an_image_is_refused()
    {
        var access = await SignUp();

        using var none = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo");
        Assert.Equal("CV_PHOTO_NOT_FOUND", (await Body(none)).GetProperty("code").GetString());

        using var refused = await Upload(access, "/api/v1/me/cv/photo", Encoding.UTF8.GetBytes("pas une image"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("PHOTO_NOT_SUPPORTED", (await Body(refused)).GetProperty("code").GetString());

        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);
        var upload = await Body(uploaded);
        Assert.Equal("image/jpeg", upload.GetProperty("contentType").GetString());
        Assert.False(upload.GetProperty("isReplaced").GetBoolean());

        using var image = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo/current");
        Assert.Equal("image/jpeg", image.Content.Headers.ContentType?.MediaType);
        // La photo est refaite : même image, autre fichier.
        Assert.Equal([0xFF, 0xD8, 0xFF], (await image.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken))[..3]);
        using var retouched = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo/retouched");
        Assert.Equal(HttpStatusCode.NotFound, retouched.StatusCode);

        using var deleted = await Send(access, HttpMethod.Delete, "/api/v1/me/cv/photo");
        Assert.True((await Body(deleted)).GetProperty("isDeleted").GetBoolean());
        using var gone = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo/current");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task UC046_a_retouch_costs_3_credits_is_chosen_by_the_candidate_and_is_dropped_when_the_photo_changes()
    {
        var access = await SignUp();
        await Relay();
        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);

        using var tooEarly = await Send(access, HttpMethod.Put, "/api/v1/me/cv/photo/choice", """{"retouched":true}""");
        Assert.Equal(HttpStatusCode.Conflict, tooEarly.StatusCode);
        Assert.Equal("PHOTO_RETOUCH_MISSING", (await Body(tooEarly)).GetProperty("code").GetString());

        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/cv/photo/retouches", """{"attire":true}""", key: "retouch-1");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        var jobId = (await Body(requested)).GetProperty("jobId").GetString()!;
        Assert.Equal(2, await Balance(access));

        Assert.Equal(1, await RunJobs());

        Assert.Equal("succeeded", (await Job(access, jobId)).GetProperty("status").GetString());
        Assert.Equal(2, await Balance(access));
        using var state = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo");
        var photo = await Body(state);
        Assert.True(photo.GetProperty("hasRetouch").GetBoolean());
        Assert.False(photo.GetProperty("usesRetouched").GetBoolean());

        using var chosen = await Send(access, HttpMethod.Put, "/api/v1/me/cv/photo/choice", """{"retouched":true}""");
        Assert.True((await Body(chosen)).GetProperty("usesRetouched").GetBoolean());
        using var retouched = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo/retouched");
        Assert.Equal(HttpStatusCode.OK, retouched.StatusCode);

        using var replaced = await Upload(access, "/api/v1/me/cv/photo", Png);
        Assert.True((await Body(replaced)).GetProperty("isReplaced").GetBoolean());
        using var after = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo");
        Assert.False((await Body(after)).GetProperty("hasRetouch").GetBoolean());
    }

    [Fact]
    public async Task UC046_without_a_photo_or_an_idempotency_key_no_credit_is_reserved()
    {
        var access = await SignUp();
        await Relay();

        using var noPhoto = await Send(access, HttpMethod.Post, "/api/v1/me/cv/photo/retouches", """{"attire":false}""", key: "retouch-1");
        using var noKey = await Send(access, HttpMethod.Post, "/api/v1/me/cv/photo/retouches", """{"attire":false}""");

        Assert.Equal(HttpStatusCode.NotFound, noPhoto.StatusCode);
        Assert.Equal("CV_PHOTO_NOT_FOUND", (await Body(noPhoto)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        Assert.Equal(5, await Balance(access));
    }

    [Fact]
    public async Task UC046_R8_a_photo_replaced_during_the_retouch_fails_the_job_and_gives_the_credits_back()
    {
        var access = await SignUp();
        await Relay();
        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);
        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/cv/photo/retouches", """{"attire":false}""", key: "retouch-1");
        var jobId = (await Body(requested)).GetProperty("jobId").GetString()!;

        using var replaced = await Upload(access, "/api/v1/me/cv/photo", Png);
        await RunJobs();

        Assert.Equal("failed", (await Job(access, jobId)).GetProperty("status").GetString());
        Assert.Equal(5, await Balance(access));
    }

    [Fact]
    public async Task UC048_the_style_starts_from_the_templates_is_remembered_and_shapes_the_pdf_and_the_word_file()
    {
        var access = await GlobalCv();
        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);

        using var initial = await Send(access, HttpMethod.Get, "/api/v1/me/cv/style");
        var defaults = await Body(initial);
        Assert.Equal("lato", defaults.GetProperty("font").GetString());
        Assert.Equal("square", defaults.GetProperty("photoShape").GetString());
        Assert.Equal(JsonValueKind.Null, defaults.GetProperty("accent").ValueKind);
        Assert.False(defaults.GetProperty("isSaved").GetBoolean());

        using var saved = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style(accent: "\"#1e3a8a\"", background: "\"#FFFBEB\""));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal("#1E3A8A", (await Body(saved)).GetProperty("accent").GetString());

        using var after = await Send(access, HttpMethod.Get, "/api/v1/me/cv/style");
        var remembered = await Body(after);
        Assert.Equal("merriweather", remembered.GetProperty("font").GetString());
        Assert.Equal("round", remembered.GetProperty("photoShape").GetString());
        Assert.Equal("#FFFBEB", remembered.GetProperty("background").GetString());
        Assert.True(remembered.GetProperty("isSaved").GetBoolean());

        foreach (var template in new[] { "classic", "modern" })
        {
            using var pdf = await Send(access, HttpMethod.Get, Document("pdf", template, "africa_fr", "fr"));
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            var bytes = await pdf.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
            Assert.InRange(bytes.Length, 1, 500 * 1024);
            using var document = PdfDocument.Open(bytes);
            Assert.Contains(document.GetPage(1).Letters, letter => letter.FontName?.Contains("Merriweather", StringComparison.Ordinal) == true);
            Assert.Contains("Awa Ngono", PdfText(bytes), StringComparison.Ordinal);
        }

        using var word = await Send(access, HttpMethod.Get, Document("docx", "classic", "africa_fr", "fr"));
        await using var stream = await word.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, TestContext.Current.CancellationToken);
        using var docx = WordprocessingDocument.Open(copy, isEditable: false);
        var main = docx.MainDocumentPart!.Document!;
        var body = main.Body!;
        Assert.Equal("FFFBEB", main.DocumentBackground?.Color?.Value);
        Assert.Contains(body.Descendants<DocumentFormat.OpenXml.Wordprocessing.RunFonts>(), font => font.Ascii?.Value == "Merriweather");
        Assert.Contains(body.Descendants<DocumentFormat.OpenXml.Wordprocessing.Color>(), color => color.Val?.Value == "1E3A8A");
    }

    [Fact]
    public async Task UC048_R3_an_unreadable_color_or_an_unknown_setting_is_refused()
    {
        var access = await SignUp();

        using var yellow = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style(text: "\"#FDE047\""));
        using var dark = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style(background: "\"#1F2937\""));
        using var font = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style(font: "comic-sans"));
        using var written = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style(accent: "\"red\""));
        using var after = await Send(access, HttpMethod.Get, "/api/v1/me/cv/style");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, yellow.StatusCode);
        Assert.Equal("CV_COLOR_UNREADABLE", (await Body(yellow)).GetProperty("code").GetString());
        Assert.Equal("CV_COLOR_UNREADABLE", (await Body(dark)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, font.StatusCode);
        Assert.Equal("CV_STYLE_INVALID", (await Body(font)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, written.StatusCode);
        Assert.False((await Body(after)).GetProperty("isSaved").GetBoolean());
    }

    [Fact]
    public async Task UC048_R7_the_style_belongs_to_one_account()
    {
        var owner = await SignUp();
        using var saved = await Send(owner, HttpMethod.Put, "/api/v1/me/cv/style", Style());
        var other = await SignUp("699999999");

        using var style = await Send(other, HttpMethod.Get, "/api/v1/me/cv/style");

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var body = await Body(style);
        Assert.Equal("lato", body.GetProperty("font").GetString());
        Assert.False(body.GetProperty("isSaved").GetBoolean());
    }

    [Fact]
    public async Task UC037_UC038_R12_deleting_the_global_cv_erases_it_with_its_photo_and_layout_and_keeps_only_the_identity()
    {
        var access = await GlobalCv();
        var before = await Balance(access);
        using var uploaded = await Upload(access, "/api/v1/me/cv/photo", Png);
        using var layout = await Send(access, HttpMethod.Put, "/api/v1/me/cv/layout", """{"template":"modern","format":"canada","showPhoto":false}""");
        using var draft = await Send(access, HttpMethod.Put, "/api/v1/me/cv/draft", DraftJson);
        using var style = await Send(access, HttpMethod.Put, "/api/v1/me/cv/style", Style());
        Assert.Equal(HttpStatusCode.OK, layout.StatusCode);
        Assert.Equal(HttpStatusCode.OK, style.StatusCode);

        using var deleted = await Send(access, HttpMethod.Delete, "/api/v1/me/cv");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.True((await Body(deleted)).GetProperty("isDeleted").GetBoolean());
        await Relay();

        using var cv = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        using var photo = await Send(access, HttpMethod.Get, "/api/v1/me/cv/photo");
        using var remembered = await Send(access, HttpMethod.Get, "/api/v1/me/cv/layout");
        using var keptDraft = await Send(access, HttpMethod.Get, "/api/v1/me/cv/draft");
        Assert.Equal(HttpStatusCode.NotFound, cv.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, photo.StatusCode);
        Assert.False((await Body(remembered)).GetProperty("isSaved").GetBoolean());
        using var rememberedStyle = await Send(access, HttpMethod.Get, "/api/v1/me/cv/style");
        Assert.False((await Body(rememberedStyle)).GetProperty("isSaved").GetBoolean());
        var kept = (await Body(keptDraft)).GetProperty("document");
        Assert.Equal("Awa Ngono", kept.GetProperty("identity").GetProperty("fullName").GetString());
        Assert.Equal(0, kept.GetProperty("experiences").GetArrayLength());
        Assert.Equal(0, kept.GetProperty("skills").GetArrayLength());
        Assert.Equal(before, await Balance(access));
    }

    [Fact]
    public async Task UC037_without_a_global_cv_there_is_nothing_to_delete()
    {
        var access = await SignUp();

        using var deleted = await Send(access, HttpMethod.Delete, "/api/v1/me/cv");

        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        Assert.Equal("GLOBAL_CV_NOT_FOUND", (await Body(deleted)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC037_deleting_ones_cv_never_touches_another_account()
    {
        var other = await GlobalCv();
        var access = await SignUp("698765432");

        using var deleted = await Send(access, HttpMethod.Delete, "/api/v1/me/cv");
        using var stillThere = await Send(other, HttpMethod.Get, "/api/v1/me/cv");

        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task Ownership_another_account_never_sees_the_photo()
    {
        var owner = await SignUp();
        using var uploaded = await Upload(owner, "/api/v1/me/cv/photo", Png);
        var other = await SignUp("699999999");

        using var image = await Send(other, HttpMethod.Get, "/api/v1/me/cv/photo/current");
        using var state = await Send(other, HttpMethod.Get, "/api/v1/me/cv/photo");

        Assert.Equal(HttpStatusCode.NotFound, image.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, state.StatusCode);
    }

    // --- Mise en place ---

    private static string Document(string kind, string template, string format, string language) =>
        $"/api/v1/me/cv/{(kind == "preview" ? "preview" : $"document.{kind}")}?template={template}&format={format}&showPhoto=true&language={language}";

    private static string Style(string font = "merriweather", string accent = "null", string text = "null", string background = "null") =>
        $$"""{"font":"{{font}}","textSize":"normal","spacing":"airy","photoShape":"round","accent":{{accent}},"textColor":{{text}},"background":{{background}}}""";

    private static string PdfText(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return string.Join("\n", document.GetPages().Select(page => string.Join(" ", page.GetWords().Select(word => word.Text))));
    }

    private static List<string?> Strings(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetString())];

    /// <summary>Un compte avec son CV global, créé par le parcours guidé (3 des 5 crédits de bienvenue).</summary>
    private async Task<string> GlobalCv()
    {
        var access = await SignUp();
        await Relay();
        using var saved = await Send(access, HttpMethod.Put, "/api/v1/me/cv/draft", DraftJson);
        using var completed = await Send(access, HttpMethod.Post, "/api/v1/me/cv/draft/complete", key: "compose-1");
        Assert.Equal(1, await RunJobs());
        return access;
    }

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Request(null, HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private async Task Relay() =>
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    private Task<int> RunJobs() => _factory.Services.GetRequiredService<AiJobRunner>().RunOnce(TestContext.Current.CancellationToken);

    private async Task<int> Balance(string access)
    {
        using var credits = await Send(access, HttpMethod.Get, "/api/v1/me/credits");
        return (await Body(credits)).GetProperty("balance").GetInt32();
    }

    private async Task<JsonElement> Job(string access, string jobId)
    {
        using var job = await Send(access, HttpMethod.Get, $"/api/v1/me/ai-jobs/{jobId}");
        Assert.Equal(HttpStatusCode.OK, job.StatusCode);
        return await Body(job);
    }

    private async Task<HttpResponseMessage> Send(string access, HttpMethod method, string url, string? json = null, string? key = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, method, url, json);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> Upload(string access, string url, byte[] content)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, HttpMethod.Put, url);
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "photo", "photo.bin");
        request.Content = form;
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpRequestMessage Request(string? access, HttpMethod method, string url, string? json = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        return request;
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }
}