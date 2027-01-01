using CvIa.Application.Notifications;
using CvIa.Domain.Notifications;
using CvIa.Infrastructure.Notifications.Readers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Notifications.Daily;

/// <summary>
/// UC-103 et UC-104 : un tour de la tâche du système. Chaque compte actif qui a une alerte ou une date limite proche, et dont le tour du jour
/// n'est pas fait, passe par <see cref="DailyNoticeSender"/> dans sa propre portée.
/// </summary>
internal sealed partial class DailyNoticeRunner(
    IServiceScopeFactory scopes, IOptions<DailyNoticeOptions> options, TimeProvider clock, ILogger<DailyNoticeRunner> logger)
{
    /// <summary>Rend le nombre de comptes prévenus.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (!IsDaytime(now))
        {
            return 0;
        }

        var sent = 0;
        foreach (var userId in await Due(now, cancellationToken))
        {
            // Un tour peut durer des heures quand le fournisseur répond mal : il s'arrête le soir, les comptes restants passent demain.
            if (!IsDaytime(clock.GetUtcNow()))
            {
                break;
            }

            // Un tour peut durer : le compte a pu être supprimé depuis la liste.
            if (await IsDeleted(userId, cancellationToken))
            {
                continue;
            }

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var channel = await scope.ServiceProvider.GetRequiredService<DailyNoticeSender>().Run(userId, cancellationToken);
                sent += channel == NoticeChannel.None ? 0 : 1;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Un compte en échec ne bloque pas les autres : il sera repris au tour suivant.
                LogAccountFailed(logger, userId, error.GetType().Name);
            }
        }

        return sent;
    }

    private async Task<bool> IsDeleted(Guid userId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CvIaDbContext>()
            .UserDeletions.AnyAsync(d => d.UserId == userId, cancellationToken);
    }

    private bool IsDaytime(DateTimeOffset now) =>
        now.UtcDateTime.Hour >= options.Value.SendFromUtcHour && now.UtcDateTime.Hour < options.Value.SendUntilUtcHour;

    private async Task<List<Guid>> Due(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var deadline = SqlDeadlineOffersReader.TextOf(today.AddDays(DailyNotice.DaysBeforeDeadline));
        var activeSince = now.AddDays(-options.Value.ActiveDays);
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        return await db.Database.SqlQuery<Guid>($"""
            SELECT due.user_id AS "Value"
            FROM (
                SELECT a.user_id FROM job_alerts a
                UNION
                SELECT s.user_id
                FROM job_offer_sheets s
                WHERE s.sheet->>'deadline' = {deadline}
                  AND NOT EXISTS (SELECT 1 FROM job_applications p WHERE p.offer_id = s.offer_id AND p.user_id = s.user_id)
                  AND NOT EXISTS (SELECT 1 FROM deadline_reminder_optouts x WHERE x.user_id = s.user_id)
            ) due
            WHERE NOT EXISTS (SELECT 1 FROM daily_notices n WHERE n.user_id = due.user_id AND n.day = {today})
              AND NOT EXISTS (SELECT 1 FROM user_deletions d WHERE d.user_id = due.user_id)
              AND EXISTS (SELECT 1 FROM session_states t WHERE t.user_id = due.user_id AND t.requested_at >= {activeSince})
            ORDER BY due.user_id
            LIMIT {options.Value.BatchSize}
            """).ToListAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Tour du jour : compte {UserId} non traité ({ErrorType})")]
    private static partial void LogAccountFailed(ILogger logger, Guid userId, string errorType);
}