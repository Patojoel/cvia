using CvIa.Domain.Shared;

namespace CvIa.Domain.Sharing;

/// <summary>Ce qu'un lien public montre.</summary>
public static class PublicPageKinds
{
    public const string Cv = "cv";
    public const string Portfolio = "portfolio";

    public static IReadOnlyList<string> All { get; } = [Cv, Portfolio];
}

/// <summary>
/// UC-100 : le lien d'une page publique, en lecture seule. Le jeton est tiré au hasard et ne se devine pas. Fermer le lien le supprime :
/// l'adresse ne marchera plus jamais, un nouveau lien a un nouveau jeton.
/// </summary>
public sealed class PublicLink : AggregateRoot
{
    private PublicLink(Guid id, Guid userId, string token, string kind, Guid? tailoredCvId, DateTimeOffset createdAt)
        : base(id)
    {
        UserId = userId;
        Token = token;
        Kind = kind;
        TailoredCvId = tailoredCvId;
        CreatedAt = createdAt;
    }

    private PublicLink(Guid id, Guid userId, string token, string kind, Guid? tailoredCvId, bool showsPhone, DateTimeOffset createdAt)
        : base(id, version: 0)
    {
        UserId = userId;
        Token = token;
        Kind = kind;
        TailoredCvId = tailoredCvId;
        ShowsPhone = showsPhone;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; }

    public string Token { get; }

    /// <summary>Une valeur de <see cref="PublicPageKinds"/>.</summary>
    public string Kind { get; }

    /// <summary>Le CV adapté montré ; <c>null</c> : le CV global ou le portfolio.</summary>
    public Guid? TailoredCvId { get; }

    /// <summary>R3 : faux tant que le candidat n'a pas choisi de montrer son numéro.</summary>
    public bool ShowsPhone { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public static PublicLink Open(Guid id, Guid userId, string token, string kind, Guid? tailoredCvId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        if (!PublicPageKinds.All.Contains(kind) || (kind == PublicPageKinds.Portfolio && tailoredCvId is not null))
        {
            throw new ArgumentException("Page publique inconnue.", nameof(kind));
        }

        return new PublicLink(id, userId, token, kind, tailoredCvId, now);
    }

    public static PublicLink Restore(Guid id, Guid userId, string token, string kind, Guid? tailoredCvId, bool showsPhone, DateTimeOffset createdAt) =>
        new(id, userId, token, kind, tailoredCvId, showsPhone, createdAt);

    public void ShowPhone(bool shows) => ShowsPhone = shows;
}