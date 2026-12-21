using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

namespace CvIa.Infrastructure.Identity.Persistence;

/// <summary>Une session s'écrit par INSERT : la ligne, puis chaque étape (intention et fin) et chaque jeton émis.</summary>
internal sealed class EfSessionRepository(CvIaDbContext db, OutboxWriter outbox) : ISessionRepository
{
    public Task Save(Session session, CancellationToken cancellationToken)
    {
        var snapshot = SessionRecordMapper.ToSnapshotRecords(session.ToSnapshot());
        if (session.IsNew)
        {
            db.Sessions.Add(snapshot.Session);
        }

        db.SessionStates.AddRange(snapshot.States);
        db.SessionCompletedSteps.AddRange(snapshot.CompletedSteps);
        db.SessionRefreshTokens.AddRange(snapshot.Tokens);

        outbox.Add(session.PullEvents());
        return Task.CompletedTask;
    }
}