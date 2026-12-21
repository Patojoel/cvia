using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>Une session est la famille de ses jetons de renouvellement. Ce lot sait l'ouvrir (UC-003) ; renouveler et fermer viennent avec UC-005 et UC-006.</summary>
public sealed class Session : AggregateRoot
{
    private readonly List<SessionStep> _newSteps = [];
    private readonly List<RefreshToken> _newTokens = [];

    private Session(Guid id, Guid userId)
        : base(id)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        UserId = userId;
    }

    public Guid UserId { get; }

    public static Session Open(Guid id, Guid userId, Guid stateId, byte[] tokenHash, DateTimeOffset now, SessionPolicy policy)
    {
        var session = new Session(id, userId);
        session._newSteps.Add(new SessionStep(stateId, "opened", now));
        session._newTokens.Add(new RefreshToken(stateId, tokenHash, now, now + policy.Lifetime));
        return session;
    }

    public SessionSnapshot ToSnapshot() => new(Id, UserId, Version, [.. _newSteps], [.. _newTokens]);
}