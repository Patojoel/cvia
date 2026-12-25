using CvIa.Application.JobApplications;
using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Persistence;

/// <summary>
/// Une candidature s'insère (INSERT strict), puis change avec la <c>version</c> lue. Envois et étapes ne font que
/// s'ajouter.
/// </summary>
internal sealed class EfJobApplicationRepository(CvIaDbContext db) : IJobApplicationRepository
{
    public async Task<JobApplication?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var record = await db.JobApplications.SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var sends = await db.JobApplicationSends.Where(s => s.ApplicationId == id && s.UserId == userId)
            .OrderBy(s => s.SentAt).ToListAsync(cancellationToken);
        var steps = await db.JobApplicationSteps.Where(s => s.ApplicationId == id && s.UserId == userId)
            .OrderBy(s => s.RecordedAt).ToListAsync(cancellationToken);
        return JobApplication.Restore(
            record.Id, record.UserId, record.OfferId, record.TailoredCvId, record.Note, record.CreatedAt,
            sends.Select(s => new ApplicationSend(s.Id, ApplicationChannels.Parse(s.Channel), s.Recipient, s.SentAt)),
            steps.Select(s => new ApplicationStep(s.Id, s.Step, s.OccursAt, s.RecordedAt)),
            record.Version);
    }

    public Task<bool> ExistsForOffer(Guid userId, Guid offerId, CancellationToken cancellationToken) =>
        db.JobApplications.AnyAsync(a => a.UserId == userId && a.OfferId == offerId, cancellationToken);

    public Task Save(JobApplication application, CancellationToken cancellationToken)
    {
        if (application.IsNew)
        {
            db.JobApplications.Add(new JobApplicationRecord
            {
                Id = application.Id,
                UserId = application.UserId,
                OfferId = application.OfferId,
                TailoredCvId = application.TailoredCvId,
                Note = application.Note,
                CreatedAt = application.CreatedAt,
            });
        }
        else
        {
            var record = Tracked(application);
            record.Note = application.Note;
            record.Version = application.Version + 1;
        }

        WriteSends(application);
        WriteSteps(application);
        return Task.CompletedTask;
    }

    public Task Delete(JobApplication application, CancellationToken cancellationToken)
    {
        // Les messages partent avec leur envoi (clé étrangère en cascade).
        var record = Tracked(application);
        db.JobApplicationSends.RemoveRange(SendsOf(application.Id));
        db.JobApplicationSteps.RemoveRange(StepsOf(application.Id));
        db.JobApplications.Remove(record);
        return Task.CompletedTask;
    }

    private JobApplicationRecord Tracked(JobApplication application)
    {
        var record = db.JobApplications.Local.Single(a => a.Id == application.Id);
        db.Entry(record).Property(a => a.Version).OriginalValue = application.Version;
        return record;
    }

    private void WriteSends(JobApplication application)
    {
        var existing = SendsOf(application.Id);
        foreach (var send in application.Sends.Where(send => existing.All(s => s.Id != send.Id)))
        {
            db.JobApplicationSends.Add(new JobApplicationSendRecord
            {
                Id = send.Id,
                ApplicationId = application.Id,
                UserId = application.UserId,
                Channel = ApplicationChannels.ToText(send.Channel),
                Recipient = send.Recipient,
                SentAt = send.SentAt,
            });
            var message = send.Message ?? throw new InvalidOperationException("Un envoi nouveau a son message.");
            db.JobApplicationMessages.Add(new JobApplicationMessageRecord
            {
                SendId = send.Id,
                UserId = application.UserId,
                Subject = message.Subject,
                Body = message.Body,
            });
        }
    }

    private void WriteSteps(JobApplication application)
    {
        var existing = StepsOf(application.Id);
        db.JobApplicationSteps.AddRange(application.Steps
            .Where(step => existing.All(s => s.Id != step.Id))
            .Select(step => new JobApplicationStepRecord
            {
                Id = step.Id,
                ApplicationId = application.Id,
                UserId = application.UserId,
                Step = step.Kind,
                OccursAt = step.OccursAt,
                RecordedAt = step.RecordedAt,
            }));
    }

    private List<JobApplicationSendRecord> SendsOf(Guid id) => db.JobApplicationSends.Local.Where(s => s.ApplicationId == id).ToList();

    private List<JobApplicationStepRecord> StepsOf(Guid id) => db.JobApplicationSteps.Local.Where(s => s.ApplicationId == id).ToList();
}