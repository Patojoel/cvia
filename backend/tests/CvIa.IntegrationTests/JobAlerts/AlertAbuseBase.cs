#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1001, CA1816, CA2213, CA1024, CA1822, CA1848, CA1873, CA1062, CA1305, CA1307, CA1310, CA1051, CA1304, CA1311
using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Reflection;
using System.Text.Json;

using CvIa.Application.Cv.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Notifications.Daily;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 : une API avec un fournisseur, un assistant et des e-mails scriptés, pour les abus des alertes et des recherches.</summary>
public abstract class AlertAbuseBase(PostgresFixture postgres) : IAsyncLifetime
{
    protected const string Alerts = "/api/v1/me/job-alerts";
    protected const string Searches = "/api/v1/me/job-searches";
    protected static readonly DateOnly Today = new(2026, 12, 25);

    protected readonly FakeProvider Provider = new();
    protected readonly FakeMailer Mailer = new();
    protected readonly CapturedLogs Logs = new();
    protected readonly SqlHook Hook = new();
    protected ICvAssistant Assistant = null!;
    protected CandidateApi Api = null!;
    protected string Connection = "";

    protected HookedAssistant Ranker => (HookedAssistant)(object)Assistant;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected virtual void Configure(IServiceCollection services)
    {
    }

    public async ValueTask InitializeAsync()
    {
        Assistant = HookedAssistant.Around(new ScriptedCvAssistant());
        Api = await CandidateApi.Start(
            postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero),
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([Logs])));
                services.Replace(ServiceDescriptor.Singleton<IJobSearchProvider>(Provider));
                services.Replace(ServiceDescriptor.Singleton<INoticeMailer>(Mailer));
                services.Replace(ServiceDescriptor.Singleton(Assistant));
                services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(Hook));
                Configure(services);
            },
            settings: new Dictionary<string, string> { ["RateLimiting:JobSearchesPerUserPerHour"] = "1000" });
        await Api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code IN ('CM', 'CA');
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant'), ('5230', 'Caissier', 'Cashier');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at)
            VALUES ('comptable', '2411', 'seed', now()), ('caissier', '5230', 'seed', now());
            """);
        Connection = await Api.Db(db => Task.FromResult(db.Database.GetConnectionString()!));
        await Api.Factory.Services.GetRequiredService<IProviderBudgetRefresh>().Refresh(Ct);
    }

    public async ValueTask DisposeAsync() => await Api.DisposeAsync();

    protected Task<int> Round() => Api.Factory.Services.GetRequiredService<DailyNoticeRunner>().RunOnce(Ct);

    protected static object Alert(string job = "Comptable", string town = "Douala", string contractType = "", string minLevel = "close") =>
        new { job, town, contractType, minLevel };

    protected async Task<Guid> Save(string access, object alert, Guid? id = null)
    {
        var alertId = id ?? Guid.CreateVersion7();
        await Api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Alerts}/{alertId}", alert);
        return alertId;
    }

    protected async Task<string> Candidate(string number = "612345678", int credits = 0)
    {
        var access = await Api.SignUpWithGlobalCv(number);
        await Api.Sql($"UPDATE credit_balances SET available = {credits}, offered = 0 WHERE user_id = '{await Api.UserId(access)}'");
        return access;
    }

    protected static List<JsonElement> Offers(JsonElement mine) => [.. mine.GetProperty("offers").EnumerateArray()];

    protected static (int Offers, int Credits) Others(JsonElement alert) =>
        (alert.GetProperty("others").GetProperty("offers").GetInt32(), alert.GetProperty("others").GetProperty("credits").GetInt32());

    protected static (int Offers, int Credits) Total(JsonElement mine) =>
        (mine.GetProperty("alerts").EnumerateArray().Sum(a => Others(a).Offers), mine.GetProperty("alerts").EnumerateArray().Sum(a => Others(a).Credits));

    protected Task<int> Number(string sql) => Api.Db(async db => (await db.Database.SqlQueryRaw<int>($"SELECT x.v AS \"Value\" FROM ({sql}) x(v)").ToListAsync(Ct))[0]);

    protected Task<string> Text(string sql) => Api.Db(async db => (await db.Database.SqlQueryRaw<string>($"SELECT x.v AS \"Value\" FROM ({sql}) x(v)").ToListAsync(Ct))[0]);

    protected Task<int> Obtained(Guid userId) => Number($"SELECT count(*)::int FROM obtained_postings WHERE fingerprint NOT LIKE 'copy:%' AND user_id = '{userId}'");

    protected Task<int> Debited(Guid userId) => Number($"SELECT coalesce(-sum(amount), 0)::int FROM credit_entries WHERE user_id = '{userId}' AND kind = 'debit'");

    /// <summary>Une annonce de notre base, avec la vraie empreinte.</summary>
    protected async Task<Guid> Posting(
        string title, string company, string location = "Douala", string body = "Corps", string words = "'trade:2411','town:douala'", string country = "CM",
        string? url = null, string contract = "cdi", DateOnly? addedOn = null, string? email = "rh@sawa.test", string? phone = null)
    {
        var (id, source, page) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var print = PostingFingerprint.Of(country, title, company, location, body);
        var night = addedOn ?? Today;
        var marked = CandidateApi.SearchWords(country, title, company, location, contract, body, words.Replace("'", "", StringComparison.Ordinal).Split(','));
        var sheet = Quoted(JsonSerializer.Serialize(
            new { title, company, location, contractType = contract, missions = new[] { "Tenir les comptes." }, skills = Array.Empty<string>(), education = "", experience = "", language = "fr", deadline = (string?)null },
            JsonSerializerOptions.Web));
        await Api.Sql($"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            VALUES ('{id}', '{country}', false, false, ARRAY[{marked}], '{night:yyyy-MM-dd}', '{Today.AddDays(90):yyyy-MM-dd}');
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on) VALUES ('{id}', '{sheet}', '{Quoted(body)}', '{night:yyyy-MM-dd}');
            INSERT INTO job_posting_contacts (posting_id, email, phone) VALUES ('{id}', {(email is null ? "NULL" : $"'{email}'")}, {(phone is null ? "NULL" : $"'{phone}'")});
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('{print}', '{id}') ON CONFLICT DO NOTHING;
            """);
        if (url is not null)
        {
            await Api.Sql($"""
                INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
                VALUES ('{source}', '{country}', 'Essai', '', 'https://{source}.test/', '{source}.test', 1);
                INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
                VALUES ('{page}', '{source}', '{url}', 'h', '{night:yyyy-MM-dd}', '{night:yyyy-MM-dd}');
                INSERT INTO source_page_readings (page_id, night, list_hash, outcome, reason, posting_id)
                VALUES ('{page}', '{night:yyyy-MM-dd}', 'h', 'kept', NULL, '{id}');
                """);
        }

        return id;
    }

    protected async Task Many(int count, string title = "Aide-comptable", string words = "'trade:2411','town:douala'", string prefix = "Sawa")
    {
        for (var n = 0; n < count; n++)
        {
            await Posting(title, $"{prefix} {(char)('a' + (n / 26))}{(char)('a' + (n % 26))}", words: words);
        }
    }

    private static string Quoted(string text) => text.Replace("'", "''", StringComparison.Ordinal).Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);

    protected static FoundPosting Found(string title, string company, string location, string url, bool isRemote = false) => new(
        title, company, location, "Tenir les comptes du mois.", [url], Today.AddDays(-2), ExpiresOn: null, IsRemote: isRemote);

    protected static object Ask(
        Guid id, bool isElsewhere = false, string countryCode = "CM", string job = "Comptable", string town = "", int offers = 10) => new
        {
            id,
            job,
            town,
            countryCode,
            offers,
            isRemote = countryCode.Length == 0,
            language = "fr",
            isElsewhere,
        };

    public sealed class FakeProvider : IJobSearchProvider
    {
        private IReadOnlyList<FoundPosting> _found = [];
        private int _calls;

        public int Calls => _calls;

        public bool IsDown { get; set; }

        public void Give(params FoundPosting[] found) => _found = found;

        public async Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
        {
            await Task.Yield();
            Interlocked.Increment(ref _calls);
            return IsDown ? throw new JobSearchUnavailable() : _found;
        }
    }

    public sealed class FakeMailer : INoticeMailer
    {
        public ConcurrentQueue<NoticeEmail> Sent { get; } = [];

        public Task<bool> Send(NoticeEmail email, CancellationToken cancellationToken)
        {
            Sent.Enqueue(email);
            return Task.FromResult(true);
        }
    }

    /// <summary>Lève l'erreur voulue sur la première commande SQL qui correspond.</summary>
    public sealed class SqlHook : DbCommandInterceptor
    {
        public Func<string, Exception?>? On { get; set; }

        public ConcurrentQueue<string> Seen { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Seen.Enqueue(command.CommandText);
            return On?.Invoke(command.CommandText) is { } error ? throw error : ValueTask.FromResult(result);
        }
    }
}

/// <summary>L'assistant scripté, avec un geste avant chaque tri.</summary>
public class HookedAssistant : DispatchProxy
{
    private ICvAssistant _inner = null!;
    private int _ranks;

    public int Ranks => _ranks;

    public Func<int, Task>? BeforeRank { get; set; }

    public ConcurrentQueue<IReadOnlyList<OfferBrief>> Ranked { get; } = [];

    public static ICvAssistant Around(ICvAssistant inner)
    {
        var proxy = Create<ICvAssistant, HookedAssistant>();
        ((HookedAssistant)(object)proxy)._inner = inner;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name != nameof(ICvAssistant.RankOffers))
        {
            return targetMethod.Invoke(_inner, args);
        }

        var call = Interlocked.Increment(ref _ranks);
        Ranked.Enqueue((IReadOnlyList<OfferBrief>)args![1]!);
        return Later(call, targetMethod, args);
    }

    private async Task<IReadOnlyList<OfferFitVerdict>> Later(int call, MethodInfo method, object?[] args)
    {
        if (BeforeRank is { } wait)
        {
            await wait(call);
        }

        return await (Task<IReadOnlyList<OfferFitVerdict>>)method.Invoke(_inner, args)!;
    }
}