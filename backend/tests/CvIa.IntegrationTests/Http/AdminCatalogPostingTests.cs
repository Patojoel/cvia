using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;


namespace CvIa.IntegrationTests.Http;

/// <summary>UC-119 R14 et UC-120 R16 en E2E : retrouver et retirer une annonce, et le rapport du matin.</summary>
public sealed class AdminCatalogPostingTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Root = "/api/v1/admin/job-catalog";
    private const string SourceA = "0193d5a0-0000-7000-8000-0000000000a1";
    private const string SourceB = "0193d5a0-0000-7000-8000-0000000000a2";
    private const string Posting = "0193d5a0-0000-7000-8000-0000000000b1";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private static readonly JsonSerializerOptions Readable = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private AdminApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres);
        await _api.AddUser(Candidate, "+237699000000");
        // Une nuit : la source A lue, la source B en échec. Deux annonces, l'une avec son contact et une copie sur la source B.
        await _api.Execute($"""
            {Source(SourceA, "Alpha")}{Source(SourceB, "Bêta")}
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until) VALUES
                ('{Posting}', 'CM', false, false, ARRAY['town:douala'], '2027-01-08', '2099-01-01'),
                ('0193d5a0-0000-7000-8000-0000000000b2', 'CM', false, false, ARRAY['town:kribi'], NULL, '2099-01-01');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on) VALUES
                ('{Posting}', '{Sheet("Comptable 100% paie_junior", "Douala")}', 'corps', '2027-01-10'),
                ('0193d5a0-0000-7000-8000-0000000000b2', '{Sheet("Chauffeur C:\\flotte", "Kribi")}', 'corps', '2027-01-09');
            INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{Posting}', 'rh@secret.test', '+237 690 00 00 00');
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('empreinte-fr', '{Posting}'), ('empreinte-en', '{Posting}');
            {Page("e1", SourceA, "https://a.exemple.test/annonces/comptable", Posting, "NULL")}
            {Page("e2", SourceB, "https://b.exemple.test/copie/77", Posting, "'copy'")}
            {Page("e3", SourceA, "https://a.exemple.test/annonces/chauffeur", "0193d5a0-0000-7000-8000-0000000000b2", "NULL")}
            INSERT INTO source_readings (id, source_id, night, requested_at) VALUES
                ('0193d5a0-0000-7000-8000-0000000000d1', '{SourceA}', '2027-01-10', '2027-01-09T23:00:00Z'),
                ('0193d5a0-0000-7000-8000-0000000000d2', '{SourceB}', '2027-01-10', '2027-01-09T23:01:00Z'),
                ('0193d5a0-0000-7000-8000-0000000000d0', '{SourceB}', '2027-01-08', '2027-01-07T23:00:00Z');
            INSERT INTO source_reading_counts (reading_id, kind, number) VALUES
                ('0193d5a0-0000-7000-8000-0000000000d1', 'listed', 2), ('0193d5a0-0000-7000-8000-0000000000d1', 'added', 1),
                ('0193d5a0-0000-7000-8000-0000000000d1', 'money', 3), ('0193d5a0-0000-7000-8000-0000000000d1', 'waiting', 4),
                ('0193d5a0-0000-7000-8000-0000000000d0', 'listed', 1);
            INSERT INTO source_reading_completed_steps (reading_id, outcome, reason, completed_at) VALUES
                ('0193d5a0-0000-7000-8000-0000000000d1', 'done', NULL, '2027-01-09T23:30:00Z'),
                ('0193d5a0-0000-7000-8000-0000000000d2', 'failed', 'unreachable', '2027-01-09T23:05:00Z'),
                ('0193d5a0-0000-7000-8000-0000000000d0', 'done', NULL, '2027-01-07T23:30:00Z');
            INSERT INTO ai_calls (id, job_id, action, called_at, country_code) VALUES
                ('0193d5a0-0000-7000-8000-0000000000f1', '0193d5a0-0000-7000-8000-0000000000d1', 'posting.read', '2027-01-09T23:10:00Z', 'CM');
            INSERT INTO ai_call_results (call_id, model, prompt_version, outcome, input_tokens, output_tokens, cost_usd_micros)
            VALUES ('0193d5a0-0000-7000-8000-0000000000f1', 'm', 'v', 'succeeded', 1, 1, 42);
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private static string Source(string id, string name)
    {
        var step = Guid.CreateVersion7();
        return $"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES ('{id}', 'CM', '{name}', '', 'https://{name}.test', '{name}', 1);
            INSERT INTO job_source_accesses (source_id, list_url, mode, revision) VALUES ('{id}', 'https://{name}.test/l', 'rss', 1);
            INSERT INTO job_source_states (id, source_id, step, requested_at) VALUES ('{step}', '{id}', 'active', '2026-12-30');
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            VALUES ('{step}', '{id}', 'active', 'confirmed', '2026-12-30');
            """;
    }

    private static string Sheet(string title, string town) => JsonSerializer.Serialize(new
    {
        title,
        company = "Sawa",
        location = town,
        language = "fr",
    });

    private static string Page(string end, string source, string url, string posting, string reason) => $"""
        INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
        VALUES ('0193d5a0-0000-7000-8000-0000000000{end}', '{source}', '{url}', 'h', '2027-01-10', '2027-01-10');
        INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
        VALUES ('0193d5a0-0000-7000-8000-0000000000{end}', '2027-01-10', 'h', 'kept', {reason}, '{posting}');
        """;

    private async Task<string[]> Search(string text)
    {
        var (status, body) = await _api.Get($"{Root}/postings?countryCode=CM&text={Uri.EscapeDataString(text)}");
        Assert.Equal(HttpStatusCode.OK, status);
        return [.. body.GetProperty("postings").EnumerateArray().Select(p => p.GetProperty("title").GetString()!)];
    }

    [Fact]
    public async Task UC119_R14_a_posting_is_found_by_title_or_address_and_never_with_its_contact()
    {
        var (status, body) = await _api.Get($"{Root}/postings?countryCode=CM&text=comptable");

        Assert.Equal(HttpStatusCode.OK, status);
        var found = Assert.Single(body.GetProperty("postings").EnumerateArray());
        Assert.Equal(
            ["id", "title", "company", "city", "countryCode", "sourceId", "sourceName", "postedOn", "addedOn", "hasContact"],
            found.EnumerateObject().Select(p => p.Name));
        Assert.Equal(("Douala", "Alpha", true), (found.GetProperty("city").GetString(), found.GetProperty("sourceName").GetString(), found.GetProperty("hasContact").GetBoolean()));
        Assert.DoesNotContain("secret.test", body.ToString(), StringComparison.Ordinal);
        Assert.Equal(["Comptable 100% paie_junior"], await Search("https://b.exemple.test/copie/77"));
    }

    [Theory]
    [InlineData("100%", 1)]
    [InlineData("paie_j", 1)]
    [InlineData("C:\\flo", 1)]
    [InlineData("%%%", 0)]
    [InlineData("___", 0)]
    [InlineData("\\\\\\", 0)]
    public async Task UC119_R14_percent_underscore_and_backslash_are_searched_as_text(string text, int found) =>
        Assert.Equal(found, (await Search(text)).Length);

    [Theory]
    [InlineData("countryCode=CM&text=ab")]
    [InlineData("countryCode=CM&text=%20%20ab%20%20")]
    [InlineData("countryCode=cm&text=abc")]
    public async Task UC119_R14_a_text_too_short_once_cleaned_is_a_bad_request(string query)
    {
        var (status, _) = await _api.Get($"{Root}/postings?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task UC119_R14_a_removed_posting_keeps_its_print_and_is_journaled_without_the_contact()
    {
        var (status, _) = await _api.Post($"{Root}/postings/{Posting}/remove", """{"reason":"Demande de rh@secret.test, fausse offre."}""");
        var (again, body) = await _api.Post($"{Root}/postings/{Posting}/remove", """{"reason":"encore"}""");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NotFound), (status, again));
        Assert.Equal("JOB_POSTING_NOT_FOUND", AdminApi.Code(body));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM removed_postings"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_postings"));
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM job_posting_contacts"));
        Assert.Equal(2L, await _api.Scalar<long>(
            "SELECT count(*) FROM source_page_readings WHERE outcome = 'removed' AND posting_id IS NULL"));
        var (_, journal) = await _api.Get("/api/v1/admin/audit-entries?action=job_posting.removed");
        var entry = Assert.Single(journal.GetProperty("entries").EnumerateArray());
        Assert.Equal(Posting, entry.GetProperty("targetId").GetString());
        Assert.DoesNotContain("secret.test", journal.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"reason":"  "}""")]
    [InlineData("""{}""")]
    public async Task UC119_R14_a_removal_without_reason_is_a_bad_request(string json)
    {
        var (status, _) = await _api.Post($"{Root}/postings/{Posting}/remove", json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task UC119_R1_the_postings_are_not_found_by_a_candidate_and_need_a_token()
    {
        var search = await _api.Get($"{Root}/postings?countryCode=CM&text=comptable", Candidate);
        var remove = await _api.Post($"{Root}/postings/{Posting}/remove", """{"reason":"x"}""", asUser: Candidate);
        var anonymous = await _api.Get($"{Root}/postings?countryCode=CM&text=comptable", Guid.Empty);

        Assert.Equal(
            (HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.Unauthorized),
            (search.Status, remove.Status, anonymous.Status));
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM removed_postings"));
    }

    [Fact]
    public async Task UC120_R16_the_morning_report_and_the_sources_say_what_the_tables_hold()
    {
        var (_, overview) = await _api.Get($"{Root}/overview");

        var cameroon = overview.GetProperty("countries")[0];
        Assert.Equal((2, 1, 0.5), (cameroon.GetProperty("openPostings").GetInt32(), cameroon.GetProperty("newPostings").GetInt32(), cameroon.GetProperty("undatedShare").GetDouble()));
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("countries")[1].GetProperty("undatedShare").ValueKind);
        var night = overview.GetProperty("lastNight");
        Assert.Equal(
            """{"night":"2027-01-10","startedAt":"2027-01-09T23:00:00+00:00","endedAt":"2027-01-09T23:30:00+00:00","sourcesRead":1,"sourcesPlanned":2,"added":1,"updated":0,"removed":0,"duplicates":0,"money":3,"waiting":4,"aiReadings":1,"maxAiReadings":300,"aiCostUsdMicros":42,"failures":[{"sourceId":"0193d5a0-0000-7000-8000-0000000000a2","name":"Bêta","countryCode":"CM","reason":"unreachable","failedNights":1,"lastReadOn":"2027-01-08"}]}""",
            JsonSerializer.Serialize(night, Readable));

        var (_, list) = await _api.Get($"{Root}/countries/CM/sources");
        var (_, beta) = await _api.Get($"{Root}/sources/{SourceB}");
        foreach (var source in new[] { list.GetProperty("sources")[1], beta })
        {
            Assert.Equal(
                (1, "2027-01-08", 1, "unreachable"),
                (source.GetProperty("openPostings").GetInt32(), source.GetProperty("lastReadOn").GetString(),
                    source.GetProperty("failedNights").GetInt32(), source.GetProperty("failureReason").GetString()));
        }
    }

    [Fact]
    public async Task UC119_R14_a_title_or_an_address_is_found_among_fifty_thousand_postings()
    {
        await _api.Execute("""
            CREATE TEMP TABLE made AS SELECT gen_random_uuid() AS id, n FROM generate_series(1, 50000) n;
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            SELECT id, CASE WHEN n % 10 = 0 THEN 'CM' ELSE 'CA' END, false, false, ARRAY['word:poste'], DATE '2026-01-01' + (n % 300), '2099-01-01' FROM made;
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
            SELECT id, jsonb_build_object('title', 'Poste ' || n, 'company', 'X', 'location', 'Douala'), repeat('texte ', 100), '2027-01-09' FROM made;
            INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
            SELECT id, '0193d5a0-0000-7000-8000-0000000000a1', 'https://a.exemple.test/p/' || n, 'h', '2027-01-09', '2027-01-09' FROM made;
            INSERT INTO source_page_readings (page_id, night, list_hash, outcome, posting_id) SELECT id, '2027-01-09', 'h', 'kept', id FROM made;
            ANALYZE;
            """);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var none = await Search("introuvable");
        TestContext.Current.TestOutputHelper!.WriteLine($"titre absent parmi 50 000 : {watch.ElapsedMilliseconds} ms");
        watch.Restart();
        var byAddress = await Search("https://a.exemple.test/p/4990");
        TestContext.Current.TestOutputHelper!.WriteLine($"adresse : {watch.ElapsedMilliseconds} ms");

        Assert.Empty(none);
        Assert.NotEmpty(byAddress);
    }
}