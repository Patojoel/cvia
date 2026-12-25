using CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Readers;

/// <summary>UC-098 : le message et sa tâche (SQL pur paramétré), chaque table filtrée par le compte du jeton.</summary>
internal sealed class SqlMyWrittenMessagesReader(CvIaDbContext db) : IMyWrittenMessagesReader
{
    public async Task<WrittenMessageRow?> Find(Guid userId, Guid messageId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<WrittenMessageRow>($"""
            SELECT m.id AS id, m.offer_id AS offer_id, m.channel AS channel, m.subject AS subject, m.body AS body,
                   s.outcome AS outcome, s.error_code AS error_code
            FROM written_messages m
            LEFT JOIN ai_job_completed_steps s ON s.job_id = m.job_id AND s.user_id = {userId}
            WHERE m.id = {messageId} AND m.user_id = {userId}
            """).ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<WrittenMessageRow>> LatestReady(Guid userId, Guid offerId, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<WrittenMessageRow>($"""
            SELECT DISTINCT ON (m.channel) m.id AS id, m.offer_id AS offer_id, m.channel AS channel, m.subject AS subject, m.body AS body,
                   NULL::text AS outcome, NULL::text AS error_code
            FROM written_messages m
            JOIN ai_jobs j ON j.id = m.job_id AND j.user_id = {userId}
            WHERE m.user_id = {userId} AND m.offer_id = {offerId} AND m.body IS NOT NULL
            ORDER BY m.channel, j.requested_at DESC, m.id
            """).ToListAsync(cancellationToken);
}