using CvIa.Application.JobApplications;
using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Persistence;

/// <summary>Un message s'insère (INSERT strict), puis reçoit son texte une fois.</summary>
internal sealed class EfWrittenMessageRepository(CvIaDbContext db) : IWrittenMessageRepository
{
    public async Task<WrittenMessage?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var record = await db.WrittenMessages.SingleOrDefaultAsync(m => m.Id == id && m.UserId == userId, cancellationToken);
        return record is null
            ? null
            : WrittenMessage.Restore(
                record.Id, record.UserId, record.OfferId, ApplicationChannels.Parse(record.Channel), record.JobId,
                record.Body is null ? null : new ApplicationMessage(record.Subject ?? "", record.Body));
    }

    public Task Save(WrittenMessage message, CancellationToken cancellationToken)
    {
        WrittenMessageRecord record;
        if (message.IsNewMessage)
        {
            record = new WrittenMessageRecord
            {
                Id = message.Id,
                UserId = message.UserId,
                OfferId = message.OfferId,
                Channel = ApplicationChannels.ToText(message.Channel),
                JobId = message.JobId,
            };
            db.WrittenMessages.Add(record);
        }
        else
        {
            record = db.WrittenMessages.Local.Single(m => m.Id == message.Id);
        }

        record.Subject = message.Message?.Subject;
        record.Body = message.Message?.Body;
        return Task.CompletedTask;
    }

    public Task DeleteAll(Guid userId, CancellationToken cancellationToken) =>
        db.WrittenMessages.Where(m => m.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}