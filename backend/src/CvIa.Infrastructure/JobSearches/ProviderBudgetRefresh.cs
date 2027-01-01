using CvIa.Application.JobSearches.Commands.KeepProviderBudget;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobSearches;

/// <summary>
/// UC-121 R10 : relit le budget du fournisseur au démarrage puis toutes les heures (toutes les minutes tant qu'aucune lecture n'est valable),
/// et après chaque recherche. L'appel réseau se fait hors de toute transaction. En panne, la dernière valeur reste.
/// </summary>
internal sealed partial class ProviderBudgetRefresh(
    IProviderUsage usage,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<ProviderBudgetRefresh> logger) : BackgroundService, IProviderBudgetRefresh
{
    private static readonly TimeSpan Every = TimeSpan.FromHours(1);
    private static readonly TimeSpan RetryWithoutReading = TimeSpan.FromMinutes(1);

    public async Task Refresh(CancellationToken cancellationToken)
    {
        if (usage.Allowance is null)
        {
            return;
        }

        try
        {
            // L'heure d'avant l'appel : une recherche lancée pendant la réponse reste comptée.
            var readAt = clock.GetUtcNow();
            if (await usage.Read(cancellationToken) is not { } read)
            {
                return;
            }

            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                .Send(new KeepProviderBudgetCommand(read, readAt), cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            // Ne fait échouer ni la recherche qui vient de finir, ni l'API.
            LogFailed(logger, error.GetType().Name);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Refresh(stoppingToken);
                await Task.Delay(await HasNoReading(stoppingToken) ? RetryWithoutReading : Every, clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // arrêt de l'application
        }
    }

    // La recherche reste fermée tant qu'aucune lecture n'est valable : autant ne pas attendre une heure.
    private async Task<bool> HasNoReading(CancellationToken cancellationToken)
    {
        if (usage.Allowance is null)
        {
            return false;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var kept = await scope.ServiceProvider.GetRequiredService<IProviderBudgetRepository>().Find(ProviderBudget.Apify, cancellationToken);
            return kept is null || !kept.IsKnownAt(clock.GetUtcNow());
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            LogFailed(logger, error.GetType().Name);
            return true;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Budget de recherche : relecture non gardée ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string errorType);
}