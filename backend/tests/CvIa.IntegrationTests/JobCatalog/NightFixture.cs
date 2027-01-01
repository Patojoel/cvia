using System.Globalization;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog.Commands.DiscardJobSource;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>Une base neuve, des sites simulés, une horloge à la main : le 10 janvier 2027 à 0 h 30, heure du Cameroun.</summary>
internal sealed class NightFixture : IAsyncDisposable
{
    public static readonly DateTimeOffset FirstNight = new(2027, 1, 9, 23, 30, 0, TimeSpan.Zero);

    private AdminApi _api = null!;
    private int _sources;

    public NightSite Site { get; } = new();

    public NightAssistant Assistant { get; } = new();

    public FakeTimeProvider Clock { get; } = new(FirstNight);

    public CapturedLogs Logs { get; } = new();

    public AdminApi Api => _api;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<NightFixture> Start(
        PostgresFixture postgres, IInterceptor? interceptor = null, params (string Key, string Value)[] settings)
    {
        var fixture = new NightFixture();
        var all = new Dictionary<string, string>
        {
            ["JobCatalog:Contact"] = "lecture@cvia.test",
            ["JobCatalog:DefaultDelaySeconds"] = "0",
        };
        foreach (var (key, value) in settings)
        {
            all[key] = value;
        }

        fixture._api = await AdminApi.Start(
            postgres,
            services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(fixture.Clock));
                services.AddHttpClient("public-web").ConfigurePrimaryHttpMessageHandler(() => fixture.Site);
                services.Replace(ServiceDescriptor.Singleton<IPostingAssistant>(provider =>
                {
                    fixture.Assistant.Calls = provider.GetRequiredService<IAiCallLog>();
                    return fixture.Assistant;
                }));
                // Serilog tient la fabrique des journaux : un fournisseur ajouté ne recevrait rien.
                services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(_ => new LoggerFactory([fixture.Logs])));
                if (interceptor is not null)
                {
                    services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(interceptor));
                }
            },
            all);
        return fixture;
    }

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    public async Task<string> Night(CancellationToken? cancellationToken = null) =>
        await _api.Factory.Services.GetRequiredService<INightPass>().RunNow(cancellationToken ?? Ct);

    // Par les dispatchers : l'horloge de la nuit est en avance, un jeton HTTP n'y passerait pas.
    public async Task<T> Send<T>(ICommand<T> command)
    {
        await using var scope = _api.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, Ct);
    }

    public async Task<T> Ask<T>(IQuery<T> query)
    {
        await using var scope = _api.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IQueryDispatcher>().Send(query, Ct);
    }

    public Task Discard(Guid sourceId) => Send(new DiscardJobSourceCommand(AdminApi.AdminId, sourceId, "Refus écrit."));

    /// <summary>Des comptes différents ont cherché ce métier en vain, la veille.</summary>
    public async Task SearchedInVain(string job, int accounts)
    {
        for (var n = 0; n < accounts; n++)
        {
            var account = Guid.CreateVersion7();
            await Api.AddUser(account, phoneNumber: null);
            await Api.Execute($"""
                INSERT INTO empty_searches (id, user_id, country_code, job, town, searched_on)
                VALUES (gen_random_uuid(), '{account}', 'CM', '{job}', '', '{Clock.GetUtcNow():yyyy-MM-dd}')
                """);
        }
    }

    public void NextNight() => Clock.Advance(TimeSpan.FromDays(1));

    /// <summary>Une source active, contrôlée, qui publie un flux RSS à <c>/jobs.xml</c>.</summary>
    public async Task<Guid> Source(string host, string country = "CM", string mode = "rss", string path = "/jobs.xml")
    {
        var id = Guid.CreateVersion7();
        var step = Guid.CreateVersion7();
        var order = (++_sources).ToString(CultureInfo.InvariantCulture);
        await _api.Execute($"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES ('{id}', '{country}', 'Source {order}', '', 'https://{host}', '{host}', 1);
            INSERT INTO job_source_accesses (source_id, list_url, mode, revision) VALUES ('{id}', 'https://{host}{path}', '{mode}', 1);
            INSERT INTO job_source_robots (source_id, checked_url, verdict, checked_at) VALUES ('{id}', 'https://{host}{path}', 'allowed', now());
            INSERT INTO job_source_terms (source_id, verdict, note, reviewer_name, reviewed_at) VALUES ('{id}', 'silent', '', 'Awa', now());
            INSERT INTO job_source_states (id, source_id, step, requested_at) VALUES ('{step}', '{id}', 'active', '2026-12-30');
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            VALUES ('{step}', '{id}', 'active', 'confirmed', '2026-12-30');
            """);
        return id;
    }

    public async Task Stop(Guid sourceId)
    {
        var step = Guid.CreateVersion7();
        await _api.Execute($"""
            INSERT INTO job_source_states (id, source_id, step, requested_at) VALUES ('{step}', '{sourceId}', 'stopped', '2027-01-10');
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            VALUES ('{step}', '{sourceId}', 'stopped', 'confirmed', '2027-01-10');
            """);
    }

    public Task<long> Count(string from) => _api.Scalar<long>($"SELECT count(*) FROM {from}");

    public Task<string> Text(string sql) => _api.Scalar<string>(sql);

    /// <summary>« done », « cut night_over »… pour la lecture d'une source cette nuit.</summary>
    public Task<string> Ended(Guid sourceId, string night = "2027-01-10") => Text($"""
        SELECT coalesce((SELECT concat_ws(' ', s.outcome, s.reason) FROM source_readings r
            JOIN source_reading_completed_steps s ON s.reading_id = r.id
            WHERE r.source_id = '{sourceId}' AND r.night = '{night}'), 'open')
        """);

    public Task<int> Number(Guid sourceId, string kind, string night = "2027-01-10") => _api.Scalar<int>($"""
        SELECT coalesce((SELECT c.number FROM source_readings r JOIN source_reading_counts c ON c.reading_id = r.id
            WHERE r.source_id = '{sourceId}' AND r.night = '{night}' AND c.kind = '{kind}'), 0)
        """);
}