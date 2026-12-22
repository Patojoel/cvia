using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Une session est la famille de ses jetons de renouvellement. Le jeton le plus récent est valable ; le précédent l'est
/// encore un court instant (deux renouvellements simultanés, réponse perdue) ; tout autre jeton rejoué est un vol.
/// Le statut se déduit des étapes : terminée après <c>logged_out</c> ou <c>revoked</c>.
/// </summary>
public sealed class Session : AggregateRoot
{
    private readonly List<SessionStep> _newSteps = [];
    private readonly List<RefreshToken> _newTokens = [];
    private bool _isEnded;
    private RefreshToken _latest;
    private RefreshToken? _previous;

    private Session(Guid id, Guid userId, RefreshToken latest)
        : base(id)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        UserId = userId;
        _latest = latest;
    }

    private Session(SessionSnapshot snapshot, SessionHistory history)
        : base(snapshot.Id, snapshot.Version)
    {
        UserId = snapshot.UserId;
        _isEnded = history.IsEnded;
        _latest = history.LatestTokens[0];
        _previous = history.LatestTokens.Count > 1 ? history.LatestTokens[1] : null;
    }

    public Guid UserId { get; }

    public static Session Open(Guid id, Guid userId, Guid stateId, byte[] tokenHash, DateTimeOffset now, SessionPolicy policy)
    {
        var first = new RefreshToken(stateId, tokenHash, now, now + policy.Lifetime);
        var session = new Session(id, userId, first);
        session._newSteps.Add(new SessionStep(stateId, "opened", now));
        session._newTokens.Add(first);
        return session;
    }

    /// <summary>Recharge une session écrite : le jeton présenté en fait partie, c'est le dépôt qui l'a trouvée par lui.</summary>
    public static Session Restore(SessionSnapshot snapshot, SessionHistory history) => new(snapshot, history);

    /// <summary>
    /// Renouvelle la session (UC-005). Terminée : <see cref="SessionEnded"/>. Dernier jeton échu : <see cref="SessionExpired"/>.
    /// Jeton précédent dans la grâce : renouvellement normal. Tout autre jeton remplacé : la session est révoquée
    /// puis <see cref="RefreshTokenReused"/> est levée.
    /// </summary>
    public RefreshToken Renew(byte[] presentedHash, Guid stateId, byte[] newHash, DateTimeOffset now, SessionPolicy policy)
    {
        if (_isEnded)
        {
            throw new SessionEnded();
        }

        if (Matches(_latest, presentedHash))
        {
            if (now >= _latest.ExpiresAt)
            {
                throw new SessionExpired();
            }
        }
        else if (!(_previous is not null && Matches(_previous, presentedHash) && now - _latest.IssuedAt < policy.PreviousTokenGrace))
        {
            _newSteps.Add(new SessionStep(stateId, "revoked", now));
            _isEnded = true;
            throw new RefreshTokenReused();
        }

        var issued = new RefreshToken(stateId, newHash, now, now + policy.Lifetime);
        _newSteps.Add(new SessionStep(stateId, "renewed", now));
        _newTokens.Add(issued);
        _previous = _latest;
        _latest = issued;
        return issued;
    }

    /// <summary>Termine la session (UC-006), même échue. Sans effet si elle est déjà terminée : renvoie alors <c>false</c>.</summary>
    public bool LogOut(Guid stateId, DateTimeOffset now)
    {
        if (_isEnded)
        {
            return false;
        }

        _newSteps.Add(new SessionStep(stateId, "logged_out", now));
        _isEnded = true;
        return true;
    }

    /// <summary>UC-010 R5 : le compte est en cours de suppression, la session est révoquée. Sans effet si elle est déjà terminée.</summary>
    public bool Revoke(Guid stateId, DateTimeOffset now)
    {
        if (_isEnded)
        {
            return false;
        }

        _newSteps.Add(new SessionStep(stateId, "revoked", now));
        _isEnded = true;
        return true;
    }

    public SessionSnapshot ToSnapshot() => new(Id, UserId, Version, [.. _newSteps], [.. _newTokens]);

    private static bool Matches(RefreshToken token, byte[] presentedHash) =>
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(token.Hash, presentedHash);
}