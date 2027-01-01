namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Ce que le ménage efface, un lot à la fois.</summary>
public enum CatalogSweep
{
    /// <summary>Les pages d'une source écartée, arrêtée depuis 7 jours ou sans lecture réussie depuis 7 nuits.</summary>
    UnreadPages,

    /// <summary>Les annonces dont le dernier jour est passé.</summary>
    ExpiredPostings,

    /// <summary>Les annonces dont la page d'origine n'est plus là. Leurs copies seront relues pour elles-mêmes.</summary>
    OrphanPostings,

    /// <summary>Les lectures de page de plus de 60 jours, remplacées depuis.</summary>
    OldPageReadings,

    /// <summary>Les pages sans annonce, hors de la liste depuis 30 nuits.</summary>
    ForgottenPages,

    /// <summary>Les lectures de source de plus de 60 jours, suivies d'une lecture réussie.</summary>
    OldReadings,

    /// <summary>Les essais de plus de 90 jours, sauf ceux qui disent encore quelque chose.</summary>
    OldTrials,

    /// <summary>Les annonces obtenues depuis plus de 60 jours dont l'empreinte n'est plus dans la base (UC-121 R12).</summary>
    ForgottenObtained,

    /// <summary>Les recherches sans résultat de plus de 60 jours.</summary>
    OldEmptySearches,
}

/// <summary>Le ménage de notre base. Des données publiques, sans propriétaire, et les deux listes des candidats qui vieillissent avec elle.</summary>
public interface ICatalogUpkeep
{
    /// <returns>Le nombre effacé, 500 au plus ; 0 quand il n'y a plus rien.</returns>
    Task<int> Sweep(CatalogSweep sweep, DateOnly night, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>
    /// Les pages de la source, et les annonces écrites avec son texte, par lots de 500. Les copies qu'un autre site en montre seront
    /// relues la nuit suivante, pour elles-mêmes. Une annonce d'un autre site, que la source ne faisait que copier, reste.
    /// </summary>
    Task RemoveSourcePostings(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>
    /// La seconde annonce donne ses empreintes et ses pages à la première, comme des copies : ni son texte ni son contact, qui est le même.
    /// </summary>
    Task<bool> Merge(Guid keptId, Guid otherId, DateOnly night, CancellationToken cancellationToken);

    /// <summary>
    /// Oublie la page. L'annonce qu'elle a écrite part avec elle et est comptée retirée ; ses copies seront relues pour elles-mêmes.
    /// </summary>
    Task ClosePage(Guid readingId, Guid pageId, CancellationToken cancellationToken);

    /// <summary>Les sources actives et les annonces ouvertes d'un pays.</summary>
    Task<(int ActiveSources, int OpenPostings)> Figures(
        string countryCode, DateOnly today, Guid? exceptSourceId, CancellationToken cancellationToken);
}