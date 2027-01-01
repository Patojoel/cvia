namespace CvIa.Domain.JobCatalog;

/// <summary>La lecture d'une source cette nuit-là. <c>IsListed</c> : sa liste est déjà écrite en entier.</summary>
public sealed record OpenedReading(Guid Id, bool IsListed, bool IsCompleted);

/// <summary>Un lien de la liste. <c>ListHash</c> : ce que la liste en dit ; changé, la page est relue.</summary>
public sealed record ListedPage(Guid Id, string Url, string ListHash, DateOnly? ListedOn);

/// <summary>Ce que la page a donné une nuit.</summary>
public sealed record PageReading(
    Guid PageId, DateOnly Night, string ListHash, string? ContentHash, string Outcome, string? Reason, Guid? PostingId);

/// <summary>Écrit par la nuit seule. Des pages publiques, sans propriétaire.</summary>
public interface ISourceReadingRepository
{
    /// <summary>Tient la source jusqu'à la fin de la transaction, pour qu'elle ne soit pas écartée pendant l'écriture.</summary>
    /// <returns><c>false</c> si elle est écartée : plus rien ne s'écrit d'elle.</returns>
    Task<bool> HoldSource(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>Comme <see cref="HoldSource"/>, par une page.</summary>
    /// <returns><c>false</c> si la page n'est plus là ou si sa source est écartée.</returns>
    Task<bool> HoldPage(Guid pageId, CancellationToken cancellationToken);

    /// <summary>Ouvre la lecture de la source pour cette nuit, ou rend celle qui existe.</summary>
    Task<OpenedReading> Open(Guid id, Guid sourceId, DateOnly night, DateTimeOffset at, CancellationToken cancellationToken);

    Task SaveList(Guid sourceId, DateOnly night, IReadOnlyList<ListedPage> pages, CancellationToken cancellationToken);

    Task SetCount(Guid readingId, string kind, int number, CancellationToken cancellationToken);

    Task AddCount(Guid readingId, string kind, CancellationToken cancellationToken);

    /// <summary>La dernière nuit lue de la page.</summary>
    Task<PageReading?> Last(Guid pageId, CancellationToken cancellationToken);

    Task<int> FailedNights(Guid pageId, string listHash, DateOnly before, CancellationToken cancellationToken);

    /// <summary>Une autre page que <paramref name="pageId"/> porte cette annonce, par sa dernière lecture.</summary>
    Task<bool> IsCopied(Guid postingId, Guid pageId, CancellationToken cancellationToken);

    /// <summary>Les autres pages qui portent cette annonce redeviennent jamais lues : la vraie peut être parmi elles.</summary>
    Task ForgetCopies(Guid postingId, Guid pageId, CancellationToken cancellationToken);

    Task Save(PageReading reading, CancellationToken cancellationToken);

    /// <summary>Une lecture finit une seule fois : déjà finie, rien ne change.</summary>
    Task Complete(Guid readingId, string outcome, string? reason, DateTimeOffset at, CancellationToken cancellationToken);
}