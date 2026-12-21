using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

/// <summary>
/// Une session s'écrit par INSERT : la ligne, puis chaque étape (intention et fin) et chaque jeton émis.
/// Une session déjà écrite ne change que par sa <c>version</c>, qui tranche deux renouvellements simultanés.
/// </summary>
internal sealed class EfSessionRepository(CvIaDbContext db, OutboxWriter outbox) : ISessionRepository
{
    private static readonly string[] EndingSteps = ["logged_out", "revoked"];

    public async Task<Session?> FindByRefreshTokenHash(byte[] tokenHash, CancellationToken cancellationToken)
    {
        var presented = await db.SessionRefreshTokens.AsNoTracking()
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => new { t.UserId, t.SessionId })
            .FirstOrDefaultAsync(cancellationToken);
        if (presented is null)
        {
            return null;
        }

        var version = await db.Sessions.AsNoTracking()
            .Where(s => s.UserId == presented.UserId && s.Id == presented.SessionId)
            .Select(s => s.Version)
            .SingleAsync(cancellationToken);
        var isEnded = await db.SessionCompletedSteps.AsNoTracking()
            .AnyAsync(s => s.UserId == presented.UserId && s.SessionId == presented.SessionId && EndingSteps.Contains(s.Step), cancellationToken);
        var latest = await db.SessionRefreshTokens.AsNoTracking()
            .Where(t => t.UserId == presented.UserId && t.SessionId == presented.SessionId)
            .OrderByDescending(t => t.IssuedAt)
            .ThenByDescending(t => t.StateId)
            .Take(2)
            .ToListAsync(cancellationToken);

        return Session.Restore(
            new SessionSnapshot(presented.SessionId, presented.UserId, version, [], []),
            new SessionHistory(isEnded, [.. latest.Select(t => new RefreshToken(t.StateId, t.TokenHash, t.IssuedAt, t.ExpiresAt))]));
    }

    public Task Save(Session session, CancellationToken cancellationToken)
    {
        var snapshot = SessionRecordMapper.ToSnapshotRecords(session.ToSnapshot());
        if (session.IsNew)
        {
            db.Sessions.Add(snapshot.Session);
        }
        else if (snapshot.States.Count > 0)
        {
            // Le jeton de concurrence est la version lue : un autre renouvellement passé entre-temps fait échouer l'UPDATE.
            var stub = new SessionRecord { Id = snapshot.Session.Id, UserId = snapshot.Session.UserId, Version = snapshot.Session.Version };
            db.Sessions.Attach(stub);
            stub.Version = snapshot.Session.Version + 1;
        }

        db.SessionStates.AddRange(snapshot.States);
        db.SessionCompletedSteps.AddRange(snapshot.CompletedSteps);
        db.SessionRefreshTokens.AddRange(snapshot.Tokens);

        outbox.Add(session.PullEvents());
        return Task.CompletedTask;
    }
}