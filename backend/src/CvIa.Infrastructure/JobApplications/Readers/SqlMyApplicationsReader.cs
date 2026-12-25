using CvIa.Application.JobApplications.Queries.ListMyApplications;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Readers;

/// <summary>UC-091 : SQL pur paramétré, chaque table filtrée par le compte du jeton, 100 lignes au plus.</summary>
internal sealed class SqlMyApplicationsReader(CvIaDbContext db) : IMyApplicationsReader
{
    /// <summary>R1 : le CV adapté prêt le plus récent de chaque offre sans candidature, dans la langue de l'offre s'il existe (UC-097).</summary>
    public async Task<IReadOnlyList<ApplicationToSend>> ToSend(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<ToSendRow>($"""
            SELECT latest.offer_id AS offer_id, latest.id AS tailored_cv_id, s.sheet->>'title' AS title, s.sheet->>'company' AS company,
                   (s.sheet->>'deadline')::date AS deadline, latest.created_at AS ready_at
            FROM (
                SELECT DISTINCT ON (t.offer_id) t.offer_id, t.id, t.created_at
                FROM tailored_cvs t
                JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
                JOIN job_offer_sheets f ON f.offer_id = t.offer_id AND f.user_id = {userId}
                WHERE t.user_id = {userId}
                  AND NOT EXISTS (SELECT 1 FROM job_applications a WHERE a.user_id = {userId} AND a.offer_id = t.offer_id)
                ORDER BY t.offer_id, (c.language = f.sheet->>'language') DESC NULLS LAST, t.created_at DESC
            ) latest
            JOIN job_offer_sheets s ON s.offer_id = latest.offer_id AND s.user_id = {userId}
            ORDER BY latest.created_at DESC
            LIMIT 100
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new ApplicationToSend(
            row.OfferId, row.TailoredCvId, row.Title ?? "", row.Company ?? "", row.Deadline, row.ReadyAt)).ToList();
    }

    public async Task<IReadOnlyList<ApplicationSummaryRow>> Sent(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<SentRow>($"""
            SELECT a.id AS id, a.offer_id AS offer_id, s.sheet->>'title' AS title, s.sheet->>'company' AS company,
                   step.step AS last_step, step.occurs_at AS occurs_at, sent.channel AS channel, sent.sends AS sends, sent.sent_at AS last_sent_at
            FROM job_applications a
            JOIN LATERAL (
                SELECT x.channel, x.sent_at, count(*) OVER ()::int AS sends
                FROM job_application_sends x
                WHERE x.application_id = a.id AND x.user_id = {userId}
                ORDER BY x.sent_at DESC
                LIMIT 1
            ) sent ON true
            LEFT JOIN LATERAL (
                SELECT y.step, y.occurs_at
                FROM job_application_steps y
                WHERE y.application_id = a.id AND y.user_id = {userId}
                ORDER BY y.recorded_at DESC, y.id DESC
                LIMIT 1
            ) step ON true
            LEFT JOIN job_offer_sheets s ON s.offer_id = a.offer_id AND s.user_id = {userId}
            WHERE a.user_id = {userId}
            ORDER BY sent.sent_at DESC, a.id DESC
            LIMIT 100
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new ApplicationSummaryRow(
            row.Id, row.OfferId, row.Title ?? "", row.Company ?? "", row.LastStep, row.OccursAt, row.Channel, row.Sends, row.LastSentAt)).ToList();
    }

    public Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.JobApplications.AsNoTracking().CountAsync(a => a.UserId == userId && a.CreatedAt >= since, cancellationToken);

    private sealed class ToSendRow
    {
        public Guid OfferId { get; set; }
        public Guid TailoredCvId { get; set; }
        public string? Title { get; set; }
        public string? Company { get; set; }
        public DateOnly? Deadline { get; set; }
        public DateTimeOffset ReadyAt { get; set; }
    }

    private sealed class SentRow
    {
        public Guid Id { get; set; }
        public Guid OfferId { get; set; }
        public string? Title { get; set; }
        public string? Company { get; set; }
        public string? LastStep { get; set; }
        public DateTimeOffset? OccursAt { get; set; }
        public string Channel { get; set; } = "";
        public int Sends { get; set; }
        public DateTimeOffset LastSentAt { get; set; }
    }
}