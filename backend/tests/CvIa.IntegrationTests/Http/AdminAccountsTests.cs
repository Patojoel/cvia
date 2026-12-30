using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-074 et UC-075 en E2E : retrouver un compte, puis voir sa fiche de support.</summary>
public sealed class AdminAccountsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string SearchUrl = "/api/v1/admin/accounts/search";
    private const string Pack = "0193f2c0-0000-7000-8000-000000000002";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres);
        await _api.AddUser(Candidate, "+237699000000", "en");
        await _api.Execute($"""
            INSERT INTO user_registrations (user_id, terms_version, terms_accepted_at)
            VALUES ('{Candidate}', '2026-12-20', '2027-01-05T10:00:00Z');
            INSERT INTO user_emails (user_id, email, verified_at) VALUES ('{Candidate}', 'awa@example.com', now())
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Theory]
    [InlineData("""{"phoneNumber":"699000000","countryCode":"CM"}""")]
    [InlineData("""{"phoneNumber":"+237 6 99 00 00 00"}""")]
    [InlineData("""{"email":" AWA@Example.com "}""")]
    [InlineData("""{"userId":"0193d5a0-0000-7000-8000-0000000000c1"}""")]
    public async Task S1_R1_an_account_is_found_by_its_full_number_its_email_or_its_identifier(string search)
    {
        var (status, body) = await _api.Post(SearchUrl, search);

        Assert.Equal(HttpStatusCode.OK, status);
        var account = Assert.Single(body.GetProperty("accounts").EnumerateArray());
        Assert.Equal(Candidate, account.GetProperty("userId").GetGuid());
        Assert.Equal("CM", account.GetProperty("countryCode").GetString());
        Assert.Equal("en", account.GetProperty("uiLanguage").GetString());
        Assert.Equal(new DateTimeOffset(2027, 1, 5, 10, 0, 0, TimeSpan.Zero), account.GetProperty("registeredAt").GetDateTimeOffset());
        Assert.DoesNotContain("699000000", body.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("awa@", body.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"phoneNumber":"699","countryCode":"CM"}""")]
    [InlineData("""{"phoneNumber":"699000000"}""")]
    [InlineData("""{"phoneNumber":"+237"}""")]
    public async Task S2_R1_an_incomplete_number_is_refused(string search)
    {
        var (status, body) = await _api.Post(SearchUrl, search);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("PHONE_NUMBER_INVALID", AdminApi.Code(body));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"email":"awa@example.com","userId":"0193d5a0-0000-7000-8000-0000000000c1"}""")]
    [InlineData("""{"name":"awa"}""")]
    public async Task R1_one_criterion_exactly_is_asked_for(string search)
    {
        var (status, _) = await _api.Post(SearchUrl, search);

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task S3_R2_an_unknown_or_erased_account_gives_no_result_and_an_unverified_email_is_not_searched()
    {
        await _api.AddUser(Guid.Parse("0193d5a0-0000-7000-8000-0000000000c2"), phoneNumber: null);
        await _api.Execute("INSERT INTO user_emails (user_id, email, verified_at) VALUES ('0193d5a0-0000-7000-8000-0000000000c2', 'ben@example.com', NULL)");

        foreach (var search in new[] { """{"phoneNumber":"+237688888888"}""", """{"email":"ben@example.com"}""" })
        {
            var (status, body) = await _api.Post(SearchUrl, search);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Empty(body.GetProperty("accounts").EnumerateArray());
        }
    }

    [Fact]
    public async Task S4_R3_an_account_being_deleted_is_found_with_the_date_of_the_request()
    {
        await _api.Execute($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{Candidate}', '2027-01-08T09:00:00Z', 'sms')");

        var (_, body) = await _api.Post(SearchUrl, """{"phoneNumber":"+237699000000"}""");

        Assert.Equal(
            new DateTimeOffset(2027, 1, 8, 9, 0, 0, TimeSpan.Zero),
            body.GetProperty("accounts")[0].GetProperty("deletionRequestedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task The_search_is_limited_per_admin_without_limiting_the_rest_of_the_admin_space()
    {
        await using var api = await AdminApi.Start(postgres, settings: new Dictionary<string, string>
        {
            ["RateLimiting:AdminSearchesPerUserPerMinute"] = "2",
        });
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await api.Post(SearchUrl, """{"userId":"0193d5a0-0000-7000-8000-0000000000c1"}""")).Status);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        Assert.Equal(HttpStatusCode.OK, (await api.Get("/api/v1/admin/audit-entries")).Status);
    }

    [Fact]
    public async Task S1_R1_the_view_shows_the_balance_the_offered_credits_and_the_confirmed_payment()
    {
        await SeedCreditsAndPayment();

        var (status, body) = await _api.Post(View(Candidate), json: null);

        Assert.Equal(HttpStatusCode.OK, status);
        var account = body.GetProperty("account");
        Assert.True(account.GetProperty("hasVerifiedPhone").GetBoolean());
        Assert.True(account.GetProperty("hasVerifiedEmail").GetBoolean());
        Assert.False(account.GetProperty("hasGoogle").GetBoolean());
        Assert.False(account.GetProperty("isAdmin").GetBoolean());
        var balance = body.GetProperty("balance");
        Assert.Equal(35, balance.GetProperty("available").GetInt32());
        Assert.Equal(5, balance.GetProperty("offered").GetInt32());
        Assert.Equal(new DateTimeOffset(2099, 4, 5, 10, 0, 0, TimeSpan.Zero), balance.GetProperty("nextOfferedExpiry").GetDateTimeOffset());
        Assert.Equal(["purchase", "welcome_bonus"], body.GetProperty("movements").EnumerateArray().Select(m => m.GetProperty("kind").GetString()));
        var payment = Assert.Single(body.GetProperty("payments").EnumerateArray());
        Assert.Equal("confirmed", payment.GetProperty("status").GetString());
        Assert.Equal("SIM-42", payment.GetProperty("providerRef").GetString());
        Assert.Equal(2500, payment.GetProperty("amountMinor").GetInt64());
        Assert.Equal("XAF", payment.GetProperty("currency").GetString());
        Assert.Equal("mtn_momo", payment.GetProperty("method").GetString());
        Assert.Equal(30, payment.GetProperty("credits").GetInt32());
        Assert.False(string.IsNullOrEmpty(payment.GetProperty("packName").GetString()));
    }

    [Fact]
    public async Task S2_R1_a_failed_and_refunded_task_shows_its_reason()
    {
        var job = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");
        var reservation = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d2");
        await _api.Execute($"""
            INSERT INTO credit_reservations (id, user_id, source_id, credits, offered_credits, reserved_at)
            VALUES ('{reservation}', '{Candidate}', '{job}', 2, 0, '2027-01-06T10:00:00Z');
            INSERT INTO credit_reservation_completed_steps (reservation_id, user_id, outcome, completed_at)
            VALUES ('{reservation}', '{Candidate}', 'refunded', '2027-01-06T10:01:00Z');
            INSERT INTO ai_jobs (id, user_id, kind, reservation_id, idempotency_key, requested_at)
            VALUES ('{job}', '{Candidate}', 'cv.tailor', '{reservation}', 'k-1', '2027-01-06T10:00:00Z');
            INSERT INTO ai_job_completed_steps (job_id, user_id, outcome, error_code, completed_at)
            VALUES ('{job}', '{Candidate}', 'failed', 'AI_UNAVAILABLE', '2027-01-06T10:01:00Z')
            """);

        var (_, body) = await _api.Post(View(Candidate), json: null);

        var task = Assert.Single(body.GetProperty("aiJobs").EnumerateArray());
        Assert.Equal("cv.tailor", task.GetProperty("kind").GetString());
        Assert.Equal("failed", task.GetProperty("status").GetString());
        Assert.Equal("AI_UNAVAILABLE", task.GetProperty("errorCode").GetString());
        Assert.Equal(2, task.GetProperty("reservedCredits").GetInt32());
        Assert.Equal("refunded", task.GetProperty("reservationOutcome").GetString());
    }

    [Fact]
    public async Task UC112_R2_a_task_paid_in_part_shows_what_it_really_cost()
    {
        var job = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");
        var reservation = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d2");
        await _api.Execute($"""
            INSERT INTO credit_reservations (id, user_id, source_id, credits, offered_credits, reserved_at)
            VALUES ('{reservation}', '{Candidate}', '{job}', 5, 0, '2027-01-06T10:00:00Z');
            INSERT INTO credit_reservation_completed_steps (reservation_id, user_id, outcome, completed_at)
            VALUES ('{reservation}', '{Candidate}', 'debited', '2027-01-06T10:01:00Z');
            INSERT INTO credit_entries (id, user_id, kind, amount, created_at, source_id)
            VALUES ('0193d5a0-0000-7000-8000-0000000000d3', '{Candidate}', 'refund', 4, '2027-01-06T10:01:00Z', '{reservation}');
            INSERT INTO ai_jobs (id, user_id, kind, reservation_id, idempotency_key, requested_at)
            VALUES ('{job}', '{Candidate}', 'job.search', '{reservation}', 'k-1', '2027-01-06T10:00:00Z');
            INSERT INTO ai_job_completed_steps (job_id, user_id, outcome, error_code, completed_at)
            VALUES ('{job}', '{Candidate}', 'succeeded', NULL, '2027-01-06T10:01:00Z')
            """);

        var (_, body) = await _api.Post(View(Candidate), json: null);

        Assert.Equal(1, Assert.Single(body.GetProperty("aiJobs").EnumerateArray()).GetProperty("reservedCredits").GetInt32());
    }

    [Fact]
    public async Task S3_R2_R3_no_content_appears_and_opening_the_view_is_written_in_the_journal()
    {
        await _api.Execute($"""
            INSERT INTO global_cvs (id, user_id, content, schema_version, updated_at, version)
            VALUES ('0193d5a0-0000-7000-8000-0000000000f1', '{Candidate}', '"EMPLOYEUR-SECRET"'::jsonb, 1, now(), 0)
            """);

        var (status, body) = await _api.Post(View(Candidate), json: null);

        Assert.Equal(HttpStatusCode.OK, status);
        var text = body.ToString();
        Assert.DoesNotContain("EMPLOYEUR-SECRET", text, StringComparison.Ordinal);
        Assert.DoesNotContain("699000000", text, StringComparison.Ordinal);
        Assert.DoesNotContain("awa@", text, StringComparison.Ordinal);
        Assert.Equal(0, body.GetProperty("balance").GetProperty("available").GetInt32());
        Assert.Equal(1, await _api.Scalar<long>(
            $"SELECT count(*) FROM admin_audit_entries WHERE action = 'support_view.opened' AND target_id = '{Candidate}' AND actor_id = '{AdminApi.AdminId}'"));
    }

    [Fact]
    public async Task An_unknown_account_has_no_view_and_leaves_no_line()
    {
        var (status, body) = await _api.Post(View(Guid.Parse("0193d5a0-0000-7000-8000-0000000000ff")), json: null);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Equal("ACCOUNT_NOT_FOUND", AdminApi.Code(body));
        Assert.Equal(0, await _api.Scalar<long>("SELECT count(*) FROM admin_audit_entries WHERE action = 'support_view.opened'"));
    }

    [Theory]
    [InlineData(SearchUrl)]
    [InlineData("/api/v1/admin/accounts/0193d5a0-0000-7000-8000-0000000000c1/views")]
    public async Task A_candidate_and_a_visitor_reach_neither_the_search_nor_the_view(string url)
    {
        const string body = """{"userId":"0193d5a0-0000-7000-8000-0000000000c1"}""";

        Assert.Equal(HttpStatusCode.NotFound, (await _api.Post(url, body, asUser: Candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Post(url, body, asUser: Guid.Empty)).Status);
    }

    private static string View(Guid userId) => $"/api/v1/admin/accounts/{userId}/views";

    // 35 crédits, dont 5 offerts : 5 de bienvenue (échéance lointaine) et 30 achetés par le pack Standard.
    private Task SeedCreditsAndPayment()
    {
        const string payment = "0193d5a0-0000-7000-8000-0000000000b1";
        const string state = "0193d5a0-0000-7000-8000-0000000000b2";
        return _api.Execute($"""
            INSERT INTO credit_balances (user_id, available, offered, version) VALUES ('{Candidate}', 35, 5, 0);
            INSERT INTO credit_entries (id, user_id, kind, amount, expires_at, created_at)
            VALUES ('0193d5a0-0000-7000-8000-0000000000e1', '{Candidate}', 'welcome_bonus', 5, '2099-04-05T10:00:00Z', '2027-01-05T10:00:00Z'),
                   ('0193d5a0-0000-7000-8000-0000000000e2', '{Candidate}', 'purchase', 30, NULL, '2027-01-06T10:00:00Z');
            INSERT INTO payments (id, user_id, pack_id, credits, amount_minor, currency, version)
            VALUES ('{payment}', '{Candidate}', '{Pack}', 30, 2500, 'XAF', 1);
            INSERT INTO payment_states (id, user_id, payment_id, step, requested_at)
            VALUES ('{state}', '{Candidate}', '{payment}', 'paid', '2027-01-06T09:59:00Z');
            INSERT INTO payment_collections (state_id, user_id, provider, method, idempotency_key)
            VALUES ('{state}', '{Candidate}', 'simulator', 'mtn_momo', 'k-pay');
            INSERT INTO payment_launches (state_id, user_id, provider, provider_ref) VALUES ('{state}', '{Candidate}', 'simulator', 'SIM-42');
            INSERT INTO payment_completed_steps (state_id, user_id, payment_id, step, outcome, completed_by, completed_at)
            VALUES ('{state}', '{Candidate}', '{payment}', 'paid', 'confirmed', 'provider:simulator', '2027-01-06T10:00:00Z')
            """);
    }
}