namespace CvIa.Infrastructure.JobOffers.Persistence;

/// <summary>L'offre donnée par le candidat, insérée une fois ; sa <c>version</c> change à chaque fiche écrite.</summary>
internal sealed class JobOfferRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Source { get; set; } = "";
    public Guid? JobId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-052 R5 : la lecture d'un lien, partagée entre les candidats (page publique : pas de <c>user_id</c>, exception notée).</summary>
internal sealed class JobOfferLinkReadingRecord
{
    public Guid Id { get; set; }
    public string UrlHash { get; set; } = "";
    public string Url { get; set; } = "";
    public string Sheet { get; set; } = "";
    public string Language { get; set; } = "";
    public DateTimeOffset ReadAt { get; set; }
}

/// <summary>La fiche de l'offre (1-1 avec <see cref="JobOfferRecord"/>, même agrégat), écrite à la fin de la lecture puis corrigée.</summary>
internal sealed class JobOfferSheetRecord
{
    public Guid OfferId { get; set; }
    public Guid UserId { get; set; }
    public string Sheet { get; set; } = "";
    public string Language { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}