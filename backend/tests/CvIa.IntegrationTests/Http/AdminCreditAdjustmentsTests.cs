using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-076 en E2E : la correction d'un solde, vue par l'admin, le journal et le candidat.</summary>
public sealed class AdminCreditAdjustmentsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres);
        await _api.AddUser(Candidate, "+237699000000");
        await _api.Execute($"""
            INSERT INTO credit_balances (user_id, available, offered, version) VALUES ('{Candidate}', 5, 0, 0);
            INSERT INTO credit_entries (id, user_id, kind, amount, created_at)
            VALUES ('0193d5a0-0000-7000-8000-0000000000e1', '{Candidate}', 'purchase', 5, '2026-01-05T10:00:00Z')
            """);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task S1_R8_the_candidate_sees_the_correction_and_never_its_comment()
    {
        var (status, body) = await Adjust(3, "key-1");

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(8, body.GetProperty("available").GetInt32());
        Assert.Equal(0, body.GetProperty("offered").GetInt32());

        var (_, credits) = await _api.Get("/api/v1/me/credits", Candidate);
        Assert.Equal(8, credits.GetProperty("balance").GetInt32());
        var entry = credits.GetProperty("entries")[0];
        Assert.Equal("adjustment", entry.GetProperty("kind").GetString());
        Assert.Equal(3, entry.GetProperty("amount").GetInt32());
        Assert.DoesNotContain("secret du support", credits.ToString(), StringComparison.Ordinal);

        var (_, journal) = await _api.Get("/api/v1/admin/audit-entries?action=credits.adjusted");
        var line = Assert.Single(journal.GetProperty("entries").EnumerateArray());
        Assert.Equal(Candidate.ToString(), line.GetProperty("targetId").GetString());
        Assert.Equal("Motif secret du support", line.GetProperty("reason").GetString());

        var (_, view) = await _api.Post($"/api/v1/admin/accounts/{Candidate}/views", json: null);
        Assert.Equal("error_reversal", view.GetProperty("movements")[0].GetProperty("adjustmentReason").GetString());
        Assert.DoesNotContain("secret du support", view.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task S8_RC4_the_same_key_sent_again_adds_the_credits_only_once()
    {
        var first = await Adjust(3, "key-1");

        var again = await Adjust(3, "key-1");
        var other = await Adjust(4, "key-1");

        Assert.Equal(HttpStatusCode.Created, again.Status);
        Assert.Equal(first.Body.GetProperty("entryId").GetGuid(), again.Body.GetProperty("entryId").GetGuid());
        Assert.Equal(8, again.Body.GetProperty("available").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, other.Status);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", AdminApi.Code(other.Body));
        Assert.Equal(1, await Count("SELECT count(*) FROM credit_entries WHERE kind = 'adjustment'"));
        Assert.Equal(1, await Count("SELECT count(*) FROM admin_audit_entries WHERE action = 'credits.adjusted'"));
    }

    [Fact]
    public async Task S5_a_commercial_gesture_is_offered_with_its_due_date()
    {
        var (_, body) = await Adjust(5, "key-1", "commercial_gesture");

        Assert.Equal(5, body.GetProperty("offered").GetInt32());
        Assert.Equal(1, await Count(
            "SELECT count(*) FROM credit_entries WHERE kind = 'adjustment' AND expires_at = created_at + interval '90 days'"));
    }

    [Theory]
    [InlineData(-6, "Retrait trop grand", HttpStatusCode.UnprocessableEntity, "INSUFFICIENT_CREDITS")]
    [InlineData(0, "Rien à corriger", HttpStatusCode.UnprocessableEntity, "CREDIT_ADJUSTMENT_OUT_OF_RANGE")]
    [InlineData(101, "Beaucoup trop", HttpStatusCode.BadRequest, null)]
    [InlineData(1, "123456789", HttpStatusCode.BadRequest, null)]
    [InlineData(1, "Numéro 699000000", HttpStatusCode.UnprocessableEntity, "CREDIT_ADJUSTMENT_COMMENT_PERSONAL_DATA")]
    public async Task S2_S3_S4_a_refused_correction_writes_nothing(int amount, string comment, HttpStatusCode expected, string? code)
    {
        var (status, body) = await Adjust(amount, "key-1", comment: comment);

        Assert.Equal(expected, status);
        if (code is not null)
        {
            Assert.Equal(code, AdminApi.Code(body));
        }

        Assert.Equal(0, await Count("SELECT count(*) FROM credit_entries WHERE kind = 'adjustment'"));
        Assert.Equal(0, await Count("SELECT count(*) FROM admin_audit_entries WHERE action = 'credits.adjusted'"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("clé avec espaces")]
    public async Task The_idempotency_key_is_required(string? key)
    {
        var (status, body) = await _api.Post(Url(Candidate), Body(1, "error_reversal", "Dix caractères"), key);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("IDEMPOTENCY_KEY_REQUIRED", AdminApi.Code(body));
    }

    [Fact]
    public async Task S6_S7_R6_R7_neither_his_own_account_nor_an_account_being_deleted_nor_an_unknown_one()
    {
        var own = await _api.Post(Url(AdminApi.AdminId), Body(1, "error_reversal", "Dix caractères"), "key-own");
        var unknown = await _api.Post(Url(Guid.CreateVersion7()), Body(1, "error_reversal", "Dix caractères"), "key-unknown");
        await _api.Execute($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{Candidate}', now(), 'sms')");
        var deleted = await Adjust(1, "key-deleted");

        Assert.Equal("CREDIT_ADJUSTMENT_OWN_ACCOUNT", AdminApi.Code(own.Body));
        Assert.Equal(HttpStatusCode.NotFound, unknown.Status);
        Assert.Equal("ACCOUNT_NOT_FOUND", AdminApi.Code(unknown.Body));
        Assert.Equal("ACCOUNT_DELETION_PENDING", AdminApi.Code(deleted.Body));
        Assert.Equal(0, await Count("SELECT count(*) FROM credit_entries WHERE kind = 'adjustment'"));
    }

    [Fact]
    public async Task S9_two_removals_at_the_same_moment_never_make_the_balance_negative()
    {
        var results = await Task.WhenAll(Adjust(-5, "key-a"), Adjust(-5, "key-b"));

        Assert.Single(results, r => r.Status == HttpStatusCode.Created);
        Assert.Single(results, r => r.Status is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity);
        Assert.Equal(0, await Count($"SELECT available FROM credit_balances WHERE user_id = '{Candidate}'"));
        Assert.Equal(1, await Count("SELECT count(*) FROM credit_entries WHERE kind = 'adjustment'"));
    }

    [Fact]
    public async Task A_candidate_and_a_visitor_cannot_correct_a_balance()
    {
        var body = Body(1, "error_reversal", "Dix caractères");

        Assert.Equal(HttpStatusCode.NotFound, (await _api.Post(Url(Candidate), body, "key-1", asUser: Candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Post(Url(Candidate), body, "key-1", asUser: Guid.Empty)).Status);
    }

    private static string Url(Guid userId) => $"/api/v1/admin/accounts/{userId}/credit-adjustments";

    private static string Body(int amount, string reason, string comment) =>
        JsonSerializer.Serialize(new { amount, reason, comment });

    private Task<(HttpStatusCode Status, JsonElement Body)> Adjust(
        int amount, string key, string reason = "error_reversal", string comment = "Motif secret du support") =>
        _api.Post(Url(Candidate), Body(amount, reason, comment), key);

    private Task<long> Count(string sql) => _api.Scalar<long>(sql.Replace("SELECT available", "SELECT available::bigint", StringComparison.Ordinal));
}