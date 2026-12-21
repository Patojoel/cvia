using System.Security.Cryptography;

using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

/// <summary>Reproduit la persistance : on n'y garde que des étapes et des jetons, et un chargement reconstruit la session.</summary>
internal sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly List<SessionSnapshot> _saved = [];
    private readonly Dictionary<Guid, Stored> _stored = [];

    public IReadOnlyList<SessionSnapshot> Saved => _saved;

    /// <summary>Les étapes écrites pour une session, dans l'ordre.</summary>
    public IReadOnlyList<string> StepsOf(Guid sessionId) => [.. _stored[sessionId].Steps.Select(s => s.Step)];

    public Task<Session?> FindByRefreshTokenHash(byte[] tokenHash, CancellationToken cancellationToken)
    {
        var stored = _stored.Values.FirstOrDefault(s => s.Tokens.Any(t => CryptographicOperations.FixedTimeEquals(t.Hash, tokenHash)));
        if (stored is null)
        {
            return Task.FromResult<Session?>(null);
        }

        var ended = stored.Steps.Any(s => s.Step is "logged_out" or "revoked");
        var latest = stored.Tokens.OrderByDescending(t => t.IssuedAt).ThenByDescending(t => t.StateId).Take(2).ToList();
        var session = Session.Restore(
            new SessionSnapshot(stored.Id, stored.UserId, stored.Version, [], []), new SessionHistory(ended, latest));
        return Task.FromResult<Session?>(session);
    }

    public Task Save(Session session, CancellationToken cancellationToken)
    {
        var snapshot = session.ToSnapshot();
        _saved.Add(snapshot);
        if (!_stored.TryGetValue(snapshot.Id, out var stored))
        {
            stored = new Stored(snapshot.Id, snapshot.UserId);
            _stored[snapshot.Id] = stored;
        }
        else
        {
            stored.Version++;
        }

        stored.Steps.AddRange(snapshot.NewSteps);
        stored.Tokens.AddRange(snapshot.NewTokens);
        return Task.CompletedTask;
    }

    private sealed class Stored(Guid id, Guid userId)
    {
        public Guid Id { get; } = id;
        public Guid UserId { get; } = userId;
        public int Version { get; set; }
        public List<SessionStep> Steps { get; } = [];
        public List<RefreshToken> Tokens { get; } = [];
    }
}