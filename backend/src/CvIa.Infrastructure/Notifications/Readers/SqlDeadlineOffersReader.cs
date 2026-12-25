using System.Globalization;

using CvIa.Application.Notifications.Ports;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Notifications.Readers;

/// <summary>
/// UC-104 : SQL paramétré, filtré par compte dans chaque table. La date de la fiche est un texte AAAA-MM-JJ (contrat jsonb) : les textes se
/// comparent comme les dates.
/// </summary>
internal sealed class SqlDeadlineOffersReader(CvIaDbContext db) : IDeadlineOffersReader
{
    private const int MaxOffers = 20;

    public async Task<IReadOnlyList<DeadlineOffer>> Between(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var first = TextOf(from);
        var last = TextOf(to);
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT s.offer_id AS offer_id, s.sheet->>'title' AS title, s.sheet->>'company' AS company, (s.sheet->>'deadline')::date AS deadline
            FROM job_offer_sheets s
            WHERE s.user_id = {userId} AND s.sheet->>'deadline' BETWEEN {first} AND {last}
              AND NOT EXISTS (SELECT 1 FROM job_applications a WHERE a.offer_id = s.offer_id AND a.user_id = {userId})
            ORDER BY s.sheet->>'deadline', s.offer_id
            LIMIT {MaxOffers}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new DeadlineOffer(row.OfferId, row.Title, row.Company, row.Deadline)).ToList();
    }

    internal static string TextOf(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private sealed class Row
    {
        public Guid OfferId { get; set; }
        public string Title { get; set; } = "";
        public string Company { get; set; } = "";
        public DateOnly Deadline { get; set; }
    }
}