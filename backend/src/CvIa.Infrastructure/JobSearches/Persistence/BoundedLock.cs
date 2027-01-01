using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>
/// Un verrou de transaction attendu 3 secondes au plus : au-delà, <see cref="ServerBusy"/> (503), rien n'est pris. L'erreur est traduite ici,
/// sinon la stratégie d'exécution la croit passagère et rejoue la commande plusieurs fois.
/// </summary>
internal static class BoundedLock
{
    public static async Task<T> Take<T>(CvIaDbContext db, Func<Task<T>> take, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlAsync($"SET LOCAL lock_timeout = '3s'", cancellationToken);
        try
        {
            var taken = await take();
            // La borne ne vaut que pour ce verrou, pas pour les écritures de la fin de la commande.
            await db.Database.ExecuteSqlAsync($"SET LOCAL lock_timeout TO DEFAULT", cancellationToken);
            return taken;
        }
        catch (Exception error) when (IsTimeout(error))
        {
            throw new ServerBusy();
        }
    }

    private static bool IsTimeout(Exception error) =>
        error is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
        || (error.InnerException is { } inner && IsTimeout(inner));
}