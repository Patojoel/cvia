using System.Collections.Concurrent;

using CvIa.Application.JobCatalog.Commands.CompleteSourceReading;
using CvIa.Application.JobCatalog.Commands.OpenSourceReading;
using CvIa.Application.JobCatalog.Night;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobCatalog.Night;

/// <summary>
/// UC-120 : un passage de nuit. Phase 1, les listes ; phase 2, les pages, pays par pays ; puis les annonces disparues, les titres sans
/// métier et le ménage. Les sites d'un même hôte se suivent, <c>MaxParallelSites</c> hôtes à la fois. Une source n'arrête jamais la
/// nuit, et sa durée est bornée.
/// Le journal ne porte que des identifiants, des nombres et des raisons d'une liste fermée.
/// </summary>
internal sealed partial class NightRunner(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IRobotsFile robots,
    IOptions<JobCatalogOptions> options,
    TimeProvider clock,
    ILogger<NightRunner> logger) : INightPass
{
    public const string Done = "done";

    private static readonly TimeSpan StopGrace = TimeSpan.FromSeconds(5);

    /// <summary>Les pages attendent toutes les listes : une liste lente ne retient pas la nuit.</summary>
    private static readonly TimeSpan LongestList = TimeSpan.FromMinutes(10);

    /// <summary>La nuit en cours, ou <c>null</c> hors de ses heures.</summary>
    public DateOnly? Tonight(DateTimeOffset now) => options.Value.Schedule() is var schedule && schedule.IsOpen(now)
        ? schedule.NightOf(now)
        : null;

    public Task<string> RunNow(CancellationToken cancellationToken) => Run(anyHour: true, cancellationToken);

    public async Task<string> Run(bool anyHour, CancellationToken cancellationToken)
    {
        if (!robots.IsOn)
        {
            return "reading_off";
        }

        var settings = options.Value;
        var schedule = settings.Schedule();
        var now = clock.GetUtcNow();
        if (!anyHour && !schedule.IsOpen(now))
        {
            return "closed";
        }

        await using var held = await NightLock.TryTake(configuration.GetConnectionString("CvIa")!, cancellationToken);
        if (held is null)
        {
            return "already_running";
        }

        var night = schedule.NightOf(now);
        var length = anyHour ? TimeSpan.FromHours(settings.EndHour - settings.StartHour) : schedule.EndsAt(now) - now;
        using var lost = new CancellationTokenSource();
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lost.Token);
        using var end = new CancellationTokenSource(length, clock);
        using var nightTime = CancellationTokenSource.CreateLinkedTokenSource(closing.Token, end.Token);
        try
        {
            var used = await Within(
                services => services.GetRequiredService<INightWork>().AiCalls(
                    night, schedule.StartOfDay(night), schedule.StartOfDay(night.AddDays(1)), closing.Token));
            var sources = await Within(services => services.GetRequiredService<INightWork>().ActiveSources(closing.Token));
            using var run = new NightRun(night, NightAiBudget.Of(settings.MaxAiReadingsPerNight, used, sources.Count));
            var pass = new Pass(this, run, held, lost, nightTime.Token, closing.Token);
            LogStarted(logger, night, sources.Count);

            await pass.OnEachSite(sources, pass.List, LongestList, NightStops.TooSlow);
            foreach (var country in sources.GroupBy(source => source.Position).OrderBy(country => country.Key))
            {
                await pass.OnEachSite([.. country], pass.ReadPages);
            }

            await pass.ThrowIfLost(closing.Token);
            await pass.CutWhatIsLeft();
            await pass.OnEachSite(sources, pass.CheckMissing);
            await pass.ThrowIfLost(closing.Token);
            await pass.ClassifyTitles();
            await pass.ThrowIfLost(closing.Token);
            await pass.Tidy();
            LogEnded(logger, night);
            return Done;
        }
        catch (OperationCanceledException) when (lost.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            LogLockLost(logger, night);
            return "lock_lost";
        }
    }

    private async Task<T> Within<T>(Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    private sealed class Pass(
        NightRunner night,
        NightRun run,
        NightLock held,
        CancellationTokenSource lost,
        CancellationToken nightTime,
        CancellationToken closing)
    {
        private readonly ConcurrentDictionary<Guid, TimeSpan> _spent = new();

        private TimeSpan SourceTime => TimeSpan.FromMinutes(night.Options.MaxSourceMinutes);

        public Task OnEachSite(
            IReadOnlyList<NightSource> sources,
            Func<IServiceProvider, NightSource, CancellationToken, Task> work,
            TimeSpan? longest = null,
            string late = NightStops.TimeLimit)
        {
            HashSet<string> hosts = [.. sources.Select(HostOf)];
            return Parallel.ForEachAsync(
                // Une page à la fois par site : les sources d'un même hôte, ou d'un hôte et de ses sous-domaines, se suivent.
                sources.GroupBy(source => hosts.Where(host => IsUnder(HostOf(source), host)).MinBy(host => host.Length)),
                new ParallelOptions { MaxDegreeOfParallelism = night.Options.MaxParallelSites, CancellationToken = closing },
                async (site, _) =>
                {
                    foreach (var source in site)
                    {
                        await OnSource(source, work, longest ?? SourceTime, late);
                    }
                });
        }

        private static string HostOf(NightSource source) =>
            new Uri(source.ListUrl).IdnHost is var host && host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;

        private static bool IsUnder(string host, string parent) =>
            host == parent || host.EndsWith("." + parent, StringComparison.Ordinal);

        // Sans le verrou, un autre passage tient peut-être la nuit : rien ne s'écrit plus.
        public async Task ThrowIfLost(CancellationToken cancellationToken)
        {
            if (!await held.IsHeld(cancellationToken))
            {
                await lost.CancelAsync();
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        public async Task List(IServiceProvider services, NightSource source, CancellationToken cancellationToken)
        {
            var reason = await services.GetRequiredService<NightSourceListing>()
                .Run(run, source, token => MayRead(source, token), cancellationToken);
            if (reason is not null)
            {
                LogSourceEnded(night.Logger, source.Id, reason);
            }
        }

        public Task ReadPages(IServiceProvider services, NightSource source, CancellationToken cancellationToken) =>
            services.GetRequiredService<NightSourcePages>().Run(
                run, source, token => MayRead(source, token),
                error => LogSourceFailed(night.Logger, source.Id, error.GetType().Name), cancellationToken);

        public Task CheckMissing(IServiceProvider services, NightSource source, CancellationToken cancellationToken) =>
            services.GetRequiredService<NightMissingPages>().Run(
                run, source, token => MayRead(source, token),
                error => LogSourceFailed(night.Logger, source.Id, error.GetType().Name), cancellationToken);

        // Le ménage ne lit aucun site : l'heure de fin ne l'arrête pas, l'arrêt de l'API si.
        public Task<bool> Tidy() => night.Within(async services =>
        {
            await services.GetRequiredService<NightUpkeep>().Run(run, error => LogUpkeepFailed(night.Logger, error.GetType().Name), closing);
            return true;
        });

        // Ce que l'heure de fin laisse ouvert attend la nuit suivante.
        public async Task CutWhatIsLeft()
        {
            var open = await night.Within(
                services => services.GetRequiredService<INightWork>().OpenReadings(run.Night, closing));
            foreach (var reading in open)
            {
                await night.Within(services => run.Write(
                    services.GetRequiredService<ICommandDispatcher>(),
                    new CompleteSourceReadingCommand(
                        reading.Id, reading.SourceId, run.Night, ReadingOutcomes.Cut, NightStops.NightOver)));
            }
        }

        public async Task ClassifyTitles()
        {
            using var time = new CancellationTokenSource(SourceTime, night.Clock);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(closing, time.Token);
            try
            {
                await night.Within(async services =>
                {
                    await services.GetRequiredService<NightTrades>().Run(run, linked.Token);
                    return true;
                });
            }
#pragma warning disable CA1031 // Le classement des titres attendra : la nuit est finie.
            catch (Exception error) when (!closing.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogTradesFailed(night.Logger, error.GetType().Name);
            }
        }

        private async Task OnSource(
            NightSource source, Func<IServiceProvider, NightSource, CancellationToken, Task> work, TimeSpan longest, string late)
        {
            if (nightTime.IsCancellationRequested)
            {
                return;
            }

            var left = SourceTime - _spent.GetValueOrDefault(source.Id);
            if (left <= TimeSpan.Zero)
            {
                await Finish(source, NightStops.TimeLimit);
                return;
            }

            using var time = new CancellationTokenSource(left < longest ? left : longest, night.Clock);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(nightTime, time.Token);
            var started = night.Clock.GetTimestamp();
            try
            {
                await Bounded(source, work, linked.Token);
            }
#pragma warning disable CA1031 // UC-120 : une source n'arrête jamais la nuit, quelle que soit sa panne.
            catch (Exception error) when (!closing.IsCancellationRequested)
#pragma warning restore CA1031
            {
                // L'heure de fin : la lecture reste ouverte, coupée à la fin du passage.
                if (!nightTime.IsCancellationRequested)
                {
                    if (!time.IsCancellationRequested)
                    {
                        LogSourceFailed(night.Logger, source.Id, error.GetType().Name);
                    }

                    await Finish(source, time.IsCancellationRequested ? late : NightStops.Error);
                }
            }
            finally
            {
                _spent.AddOrUpdate(source.Id, night.Clock.GetElapsedTime(started), (_, before) => before + night.Clock.GetElapsedTime(started));
            }
        }

        // Un jeton n'interrompt pas un fil bloqué dans une analyse : passé un court délai, la source est laissée là, sans l'attendre.
        private async Task Bounded(
            NightSource source, Func<IServiceProvider, NightSource, CancellationToken, Task> work, CancellationToken sourceTime)
        {
            var reading = Task.Run(
                async () =>
                {
                    await using var scope = night.Scopes.CreateAsyncScope();
                    await work(scope.ServiceProvider, source, sourceTime);
                },
                CancellationToken.None);
            try
            {
                await reading.WaitAsync(sourceTime);
            }
            catch (OperationCanceledException) when (sourceTime.IsCancellationRequested)
            {
                try
                {
                    // Le temps de s'arrêter proprement et d'écrire une lecture déjà payée.
                    await reading.WaitAsync(StopGrace, CancellationToken.None);
                }
                catch (TimeoutException)
                {
                    // Sa panne éventuelle est lue ; après le passage, ses écritures sont refusées.
                    _ = reading.ContinueWith(
                        late => late.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
                    throw new OperationCanceledException(sourceTime);
                }

                throw;
            }
        }

        private async Task Finish(NightSource source, string reason)
        {
            try
            {
                await night.Within(async services =>
                {
                    var commands = services.GetRequiredService<ICommandDispatcher>();
                    var reading = await run.Write(commands, new OpenSourceReadingCommand(source.Id, run.Night));
                    return await run.Write(
                        commands,
                        new CompleteSourceReadingCommand(
                            reading.ReadingId, source.Id, run.Night, NightStops.OutcomeOf(reason), reason));
                });
                LogSourceEnded(night.Logger, source.Id, reason);
            }
#pragma warning disable CA1031 // La base en panne : la source sera reprise.
            catch (Exception error)
#pragma warning restore CA1031
            {
                LogSourceFailed(night.Logger, source.Id, error.GetType().Name);
            }
        }

        // UC-120 R2 : la source est relue avant chaque demande au site, et le verrou vérifié.
        private async Task<bool> MayRead(NightSource source, CancellationToken cancellationToken)
        {
            await ThrowIfLost(cancellationToken);
            await using var scope = night.Scopes.CreateAsyncScope();
            try
            {
                var current = await scope.ServiceProvider.GetRequiredService<IJobSourceRepository>().Get(source.Id, cancellationToken);
                return current.CanBeReadAtNight(source.Revision);
            }
            catch (JobSourceNotFound)
            {
                return false;
            }
        }
    }

    private IServiceScopeFactory Scopes => scopes;

    private JobCatalogOptions Options => options.Value;

    private TimeProvider Clock => clock;

    private ILogger Logger => logger;

    [LoggerMessage(Level = LogLevel.Information, Message = "Nuit {Night} : {Sources} sources actives")]
    private static partial void LogStarted(ILogger logger, DateOnly night, int sources);

    [LoggerMessage(Level = LogLevel.Information, Message = "Nuit {Night} terminée")]
    private static partial void LogEnded(ILogger logger, DateOnly night);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nuit {Night} : verrou perdu, passage arrêté")]
    private static partial void LogLockLost(ILogger logger, DateOnly night);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Source {SourceId} : {Reason}")]
    private static partial void LogSourceEnded(ILogger logger, Guid sourceId, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Source {SourceId} : panne ({ErrorType})")]
    private static partial void LogSourceFailed(ILogger logger, Guid sourceId, string errorType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Titres sans métier : panne ({ErrorType})")]
    private static partial void LogTradesFailed(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Ménage : panne ({ErrorType})")]
    private static partial void LogUpkeepFailed(ILogger logger, string errorType);
}