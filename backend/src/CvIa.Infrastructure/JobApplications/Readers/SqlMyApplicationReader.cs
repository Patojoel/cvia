using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.JobOffers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Readers;

/// <summary>Le détail en trois lectures (candidature et fiche, envois et messages, étapes), chacune filtrée par le compte du jeton.</summary>
internal sealed class SqlMyApplicationReader(CvIaDbContext db) : IMyApplicationReader
{
    public async Task<ApplicationRow?> Find(Guid userId, Guid applicationId, CancellationToken cancellationToken)
    {
        var row = (await db.Database.SqlQuery<Row>($"""
            SELECT a.id AS id, a.offer_id AS offer_id, a.tailored_cv_id AS tailored_cv_id, a.note AS note, a.version AS version,
                   s.sheet::text AS sheet
            FROM job_applications a
            JOIN job_offer_sheets s ON s.offer_id = a.offer_id AND s.user_id = {userId}
            WHERE a.id = {applicationId} AND a.user_id = {userId}
            """).ToListAsync(cancellationToken)).SingleOrDefault();
        if (row is null)
        {
            return null;
        }

        var sends = await db.Database.SqlQuery<ApplicationSendReadModel>($"""
            SELECT x.id AS id, x.channel AS channel, x.recipient AS recipient, m.subject AS subject, m.body AS body, x.sent_at AS sent_at
            FROM job_application_sends x
            JOIN job_application_messages m ON m.send_id = x.id AND m.user_id = {userId}
            WHERE x.application_id = {applicationId} AND x.user_id = {userId}
            ORDER BY x.sent_at, x.id
            """).ToListAsync(cancellationToken);
        var steps = await db.JobApplicationSteps.AsNoTracking()
            .Where(s => s.ApplicationId == applicationId && s.UserId == userId)
            .OrderBy(s => s.RecordedAt).ThenBy(s => s.Id)
            .Select(s => new ApplicationStepReadModel(s.Id, s.Step, s.OccursAt, s.RecordedAt))
            .ToListAsync(cancellationToken);
        var sheet = JobOfferSheetJson.Deserialize(row.Sheet);
        return new ApplicationRow(
            row.Id, row.OfferId, row.TailoredCvId, sheet.Title, sheet.Company, sheet.Location, sheet.Deadline, row.Note, row.Version, sends, steps);
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid OfferId { get; set; }
        public Guid? TailoredCvId { get; set; }
        public string Note { get; set; } = "";
        public int Version { get; set; }
        public string Sheet { get; set; } = "";
    }
}