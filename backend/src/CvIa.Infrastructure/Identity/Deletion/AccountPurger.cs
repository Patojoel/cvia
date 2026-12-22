using CvIa.Application.Identity.Commands.PurgeDeletedAccount;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Deletion;

/// <summary>
/// UC-011 : un tour de la tâche du système. Chaque compte dont la suppression date de 30 jours passe par
/// <see cref="PurgeDeletedAccountCommand"/>, dans sa propre transaction.
/// </summary>
internal sealed partial class AccountPurger(
    IServiceScopeFactory scopes,
    IOptions<AccountPurgeOptions> options,
    TimeProvider clock,
    ILogger<AccountPurger> logger)
{
    /// <summary>Rend le nombre de comptes effacés.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var due = await DueAccounts(clock.GetUtcNow() - User.DeletionGracePeriod, options.Value.BatchSize, cancellationToken);
        var purged = 0;
        foreach (var userId in due)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var response = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new PurgeDeletedAccountCommand(userId), cancellationToken);
                purged += response.IsPurged ? 1 : 0;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Un compte en échec ne bloque pas les autres : il sera repris au tour suivant.
                LogPurgeFailed(logger, error.GetType().Name);
            }
        }

        return purged;
    }

    private async Task<List<Guid>> DueAccounts(DateTimeOffset requestedBefore, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        return await db.UserDeletions.AsNoTracking()
            .Where(d => d.RequestedAt <= requestedBefore)
            .OrderBy(d => d.RequestedAt)
            .Select(d => d.UserId)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    // Ni l'id du compte ni une donnée personnelle dans le journal : le compte est en cours d'effacement.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Purge des comptes : un compte non effacé ({ErrorType})")]
    private static partial void LogPurgeFailed(ILogger logger, string errorType);
}