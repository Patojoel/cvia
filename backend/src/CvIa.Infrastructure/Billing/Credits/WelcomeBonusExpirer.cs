using CvIa.Application.Billing.Commands.ExpireWelcomeBonus;
using CvIa.Application.Shared;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Credits;

/// <summary>
/// UC-024 : un tour de la tâche du système. Les lots de crédits offerts échus et pas encore traités, du plus ancien au plus récent,
/// passent chacun par <see cref="ExpireWelcomeBonusCommand"/>, dans sa propre transaction.
/// </summary>
internal sealed partial class WelcomeBonusExpirer(
    IServiceScopeFactory scopes,
    IOptions<CreditExpiryOptions> options,
    TimeProvider clock,
    ILogger<WelcomeBonusExpirer> logger)
{
    /// <summary>Rend le nombre de lots traités.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var due = await DueLots(clock.GetUtcNow(), options.Value.BatchSize, cancellationToken);
        var processed = 0;
        foreach (var lot in due)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var response = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new ExpireWelcomeBonusCommand(lot.UserId, lot.Id), cancellationToken);
                processed += response.IsProcessed ? 1 : 0;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Un compte en échec ne bloque pas les autres : il sera repris au tour suivant.
                LogLotFailed(logger, lot.Id, error.GetType().Name);
            }
        }

        return processed;
    }

    private async Task<List<DueLot>> DueLots(DateTimeOffset now, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        return await db.Database.SqlQuery<DueLot>($"""
            SELECT e.id AS id, e.user_id AS user_id
            FROM credit_entries e
            WHERE e.kind = {BillingCodes.WelcomeBonus} AND e.expires_at <= {now}
              AND NOT EXISTS (SELECT 1 FROM credit_entries x WHERE x.kind = {BillingCodes.Expiry} AND x.source_id = e.id)
            ORDER BY e.expires_at, e.id
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Crédits offerts : lot {LotId} non traité ({ErrorType})")]
    private static partial void LogLotFailed(ILogger logger, Guid lotId, string errorType);

    private sealed class DueLot
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
    }
}