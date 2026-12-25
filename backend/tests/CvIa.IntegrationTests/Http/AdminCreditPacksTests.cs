using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-077 à UC-079 en E2E : les packs réglés par l'admin, vus par le journal, le candidat et un paiement en attente.</summary>
public sealed class AdminCreditPacksTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/admin/countries/CM/credit-packs";
    private const string WebhookSecret = "test-simulator-secret-0123456789abcdef";
    private const string DiscoveryId = "0193f2c0-0000-7000-8000-000000000001";
    private const string StandardId = "0193f2c0-0000-7000-8000-000000000002";
    private const string ProId = "0193f2c0-0000-7000-8000-000000000003";
    private const string NewId = "0193f2c0-0000-7000-8000-000000000004";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres, settings: new Dictionary<string, string>
        {
            ["Billing:Payments:EnableSimulator"] = "true",
            ["Billing:Payments:SimulatorWebhookSecret"] = WebhookSecret,
        });
        await _api.AddUser(Candidate, "+237699000000");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC077_S1_a_new_pack_is_in_the_currency_of_the_country_off_sale_and_journaled()
    {
        var (status, body) = await _api.Post(Url, NewPack(), idempotencyKey: null);
        var again = await _api.Post(Url, NewPack(), idempotencyKey: null);
        var other = await _api.Post(Url, NewPack(credits: 60), idempotencyKey: null);

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(1, body.GetProperty("version").GetInt32());
        Assert.Equal(HttpStatusCode.Created, again.Status);
        Assert.Equal(1, again.Body.GetProperty("version").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, other.Status);

        var (_, settings) = await _api.Get(Url);
        Assert.Equal("XAF", settings.GetProperty("currency").GetString());
        var pack = settings.GetProperty("packs").EnumerateArray().Last();
        Assert.Equal("Grand", pack.GetProperty("nameFr").GetString());
        Assert.Equal("Large", pack.GetProperty("nameEn").GetString());
        Assert.Equal(4, pack.GetProperty("position").GetInt32());
        Assert.False(pack.GetProperty("isOnSale").GetBoolean());
        Assert.DoesNotContain("Grand", (await CandidatePacks()).ToString(), StringComparison.Ordinal);
        Assert.Equal(1, await Journaled("credit_pack.added"));
    }

    [Theory]
    [InlineData(0, 4_000, "CREDIT_PACK_CREDITS_OUT_OF_RANGE")]
    [InlineData(1_001, 4_000, "CREDIT_PACK_CREDITS_OUT_OF_RANGE")]
    [InlineData(50, 0, "CREDIT_PACK_PRICE_INVALID")]
    [InlineData(50, 499, "CREDIT_PACK_PRICE_INVALID")]
    public async Task UC077_S2_a_pack_outside_the_bounds_is_refused(int credits, long price, string code)
    {
        var (status, body) = await _api.Post(Url, NewPack(credits, price), idempotencyKey: null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal(code, AdminApi.Code(body));
        Assert.Equal(0, await Journaled("credit_pack.added"));
    }

    [Fact]
    public async Task UC077_a_pack_without_name_or_id_is_refused_and_an_unknown_country_is_not_found()
    {
        var noName = await _api.Post(Url, NewPack().Replace("Grand", " ", StringComparison.Ordinal), idempotencyKey: null);
        var noId = await _api.Post(Url, NewPack().Replace(NewId, Guid.Empty.ToString(), StringComparison.Ordinal), idempotencyKey: null);
        var unknown = await _api.Get("/api/v1/admin/countries/ZZ/credit-packs");

        Assert.Equal(HttpStatusCode.BadRequest, noName.Status);
        Assert.Equal(HttpStatusCode.BadRequest, noId.Status);
        Assert.Equal(HttpStatusCode.NotFound, unknown.Status);
        Assert.Equal("COUNTRY_NOT_FOUND", AdminApi.Code(unknown.Body));
    }

    [Fact]
    public async Task UC078_S1_S3_a_pending_payment_keeps_its_price_and_the_candidate_sees_the_new_one()
    {
        var paymentId = await StartPayment(StandardId);

        var (status, _) = await _api.Put($"{Url}/{StandardId}", Revision("Standard", 30, 3_000, position: 2, version: 0));
        Assert.Equal(HttpStatusCode.NoContent, status);
        Assert.Equal(HttpStatusCode.NoContent, await Confirm(paymentId, 2_500));

        Assert.Equal("confirmed", (await _api.Get($"/api/v1/me/payments/{paymentId}", Candidate)).Body.GetProperty("status").GetString());
        Assert.Equal(30, await _api.Scalar<int>($"SELECT credits FROM payments WHERE id = '{paymentId}'"));
        Assert.Equal(3_000, (await CandidatePacks()).GetProperty("packs")[1].GetProperty("priceMinor").GetInt64());
        Assert.Equal(1, await Journaled("credit_pack.revised"));
    }

    [Fact]
    public async Task UC078_R4_a_candidate_who_saw_the_old_price_does_not_pay_the_new_one()
    {
        await _api.Put($"{Url}/{StandardId}", Revision("Standard", 30, 3_000, position: 2, version: 0));

        var refused = await _api.Post("/api/v1/me/payments", PaymentBody(StandardId), idempotencyKey: "pack-1", asUser: Candidate);

        Assert.Equal((HttpStatusCode.Conflict, "CREDIT_PACK_CHANGED"), (refused.Status, AdminApi.Code(refused.Body)));
        Assert.Equal(0, await _api.Scalar<long>("SELECT count(*) FROM payments"));
    }

    [Fact]
    public async Task UC076_R9_a_payment_corrected_by_the_support_then_confirmed_is_credited_once()
    {
        var paymentId = await StartPayment(StandardId);
        var correction = JsonSerializer.Serialize(new { amount = 30, reason = "uncredited_payment", sourceId = paymentId, comment = "Paiement sans réponse" });
        var url = $"/api/v1/admin/accounts/{Candidate}/credit-adjustments";

        Assert.Equal(HttpStatusCode.Created, (await _api.Post(url, correction, "correction-1")).Status);
        // Un second admin, ou le même avec une autre clé.
        Assert.Equal(HttpStatusCode.Conflict, (await _api.Post(url, correction, "correction-2")).Status);
        Assert.Equal(HttpStatusCode.NoContent, await Confirm(paymentId, 2_500));
        await PurchaseHandled();

        Assert.Equal(30, await _api.Scalar<int>($"SELECT available FROM credit_balances WHERE user_id = '{Candidate}'"));
        Assert.Equal("CREDIT_ADJUSTMENT_SOURCE_INVALID", AdminApi.Code((await _api.Post(
            url, JsonSerializer.Serialize(new { amount = 1, reason = "uncredited_payment", sourceId = Guid.CreateVersion7(), comment = "Paiement inconnu" }), "correction-3")).Body));
    }

    [Fact]
    public async Task UC078_S2_featuring_Pro_takes_the_mark_off_Standard()
    {
        var (status, _) = await _api.Put("/api/v1/admin/countries/CM/featured-pack", $$"""{"packId":"{{ProId}}","version":0}""");

        Assert.Equal(HttpStatusCode.NoContent, status);
        var packs = (await CandidatePacks()).GetProperty("packs").EnumerateArray();
        Assert.Equal([false, false, true], packs.Select(p => p.GetProperty("isFeatured").GetBoolean()));
        Assert.Equal(1, await Journaled("credit_pack.featured"));
    }

    [Fact]
    public async Task UC078_S4_the_second_admin_saving_an_old_version_is_refused()
    {
        var first = await _api.Put($"{Url}/{StandardId}", Revision("Standard", 30, 3_000, position: 2, version: 0));
        var second = await _api.Put($"{Url}/{StandardId}", Revision("Standard", 30, 3_500, position: 2, version: 0));
        var same = await _api.Put($"{Url}/{StandardId}", Revision("Standard", 30, 3_000, position: 2, version: 0));

        Assert.Equal(HttpStatusCode.NoContent, first.Status);
        Assert.Equal(HttpStatusCode.Conflict, second.Status);
        Assert.Equal(HttpStatusCode.NoContent, same.Status);
        Assert.Equal(1, await Journaled("credit_pack.revised"));
    }

    [Fact]
    public async Task UC078_R1_moving_a_pack_first_shifts_the_others_and_renames_it()
    {
        await _api.Put($"{Url}/{ProId}", Revision("Maxi", 70, 5_000, position: 1, version: 0));

        var (_, settings) = await _api.Get(Url);
        var packs = settings.GetProperty("packs").EnumerateArray().ToList();
        Assert.Equal(["Maxi", "Découverte", "Standard"], packs.Select(p => p.GetProperty("nameFr").GetString()));
        Assert.Equal([1, 2, 3], packs.Select(p => p.GetProperty("position").GetInt32()));
    }

    [Fact]
    public async Task UC079_S1_S3_a_withdrawn_pack_is_still_credited_no_longer_offered_and_comes_back_at_its_place()
    {
        var paymentId = await StartPayment(DiscoveryId);

        Assert.Equal(HttpStatusCode.NoContent, (await Sale(DiscoveryId, onSale: false, confirm: false, version: 0)).Status);
        Assert.Equal(HttpStatusCode.NoContent, await Confirm(paymentId, 1_000));
        var refused = await _api.Post(
            "/api/v1/me/payments", PaymentBody(DiscoveryId), idempotencyKey: "after-withdrawal", asUser: Candidate);

        Assert.Equal("confirmed", (await _api.Get($"/api/v1/me/payments/{paymentId}", Candidate)).Body.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.Status);
        Assert.Equal("CREDIT_PACK_UNAVAILABLE", AdminApi.Code(refused.Body));
        Assert.Equal(2, (await CandidatePacks()).GetProperty("packs").GetArrayLength());

        Assert.Equal(HttpStatusCode.NoContent, (await Sale(DiscoveryId, onSale: true, confirm: false, version: 1)).Status);
        Assert.Equal("Découverte", (await CandidatePacks()).GetProperty("packs")[0].GetProperty("name").GetString());
        Assert.Equal(1, await Journaled("credit_pack.withdrawn"));
        Assert.Equal(1, await Journaled("credit_pack.put_on_sale"));
    }

    [Fact]
    public async Task UC079_S2_withdrawing_the_last_pack_needs_a_confirmation_and_closes_the_top_up()
    {
        await Sale(DiscoveryId, onSale: false, confirm: false, version: 0);
        await Sale(StandardId, onSale: false, confirm: false, version: 1);

        var refused = await Sale(ProId, onSale: false, confirm: false, version: 2);
        var confirmed = await Sale(ProId, onSale: false, confirm: true, version: 2);

        Assert.Equal("LAST_CREDIT_PACK_ON_SALE", AdminApi.Code(refused.Body));
        Assert.Equal(HttpStatusCode.NoContent, confirmed.Status);
        var candidate = await CandidatePacks();
        Assert.Equal(0, candidate.GetProperty("packs").GetArrayLength());
    }

    [Fact]
    public async Task A_candidate_and_a_visitor_cannot_touch_the_packs()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Post(Url, NewPack(), asUser: Candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get(Url, Guid.Empty)).Status);
    }

    private static string NewPack(int credits = 50, long price = 4_000) =>
        $$"""{"id":"{{NewId}}","nameFr":"Grand","nameEn":"Large","credits":{{credits}},"priceMinor":{{price}},"version":0}""";

    private static string Revision(string name, int credits, long price, int position, int version) =>
        $$"""{"nameFr":"{{name}}","nameEn":"{{name}}","credits":{{credits}},"priceMinor":{{price}},"position":{{position}},"version":{{version}}}""";

    /// <summary>Le pack tel que le candidat l'a vu avant tout changement.</summary>
    private static string PaymentBody(string packId) => JsonSerializer.Serialize(new
    {
        packId,
        credits = packId == DiscoveryId ? 10 : 30,
        priceMinor = packId == DiscoveryId ? 1_000 : 2_500,
        method = "mtn_momo",
        payerNationalNumber = "699887766",
    });

    private Task<(HttpStatusCode Status, JsonElement Body)> Sale(string packId, bool onSale, bool confirm, int version) => _api.Put(
        $"{Url}/{packId}/sale",
        JsonSerializer.Serialize(new { onSale, confirmCloseTopUp = confirm, version }));

    private async Task<JsonElement> CandidatePacks() => (await _api.Get("/api/v1/me/credit-packs", Candidate)).Body;

    private async Task<Guid> StartPayment(string packId)
    {
        var (status, body) = await _api.Post("/api/v1/me/payments", PaymentBody(packId), idempotencyKey: "pack-1", asUser: Candidate);
        Assert.Equal(HttpStatusCode.Created, status);
        return body.GetProperty("paymentId").GetGuid();
    }

    private async Task<HttpStatusCode> Confirm(Guid paymentId, long amountMinor)
    {
        var json = $$"""{"paymentId":"{{paymentId}}","status":"confirmed","amountMinor":{{amountMinor}},"currency":"XAF"}""";
        using var client = _api.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/payments/simulator")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(
            "X-Simulator-Signature",
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), Encoding.UTF8.GetBytes(json))));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    /// <summary>Le relais de l'outbox tourne dans l'API : on attend que l'abonné des crédits ait traité la confirmation.</summary>
    private async Task PurchaseHandled()
    {
        for (var i = 0; i < 100 && await _api.Scalar<long>("SELECT count(*) FROM processed_events WHERE consumer = 'billing.credit_purchase'") == 0; i++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Equal(1, await _api.Scalar<long>("SELECT count(*) FROM processed_events WHERE consumer = 'billing.credit_purchase'"));
    }

    private Task<long> Journaled(string action) =>
        _api.Scalar<long>($"SELECT count(*) FROM admin_audit_entries WHERE action = '{action}'");
}