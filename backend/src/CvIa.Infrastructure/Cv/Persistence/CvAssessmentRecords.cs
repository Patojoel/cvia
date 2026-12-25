namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-094 R1 : la grille d'une offre (5 colonnes), relue quand sa fiche change.</summary>
internal sealed class OfferGridRecord
{
    public Guid OfferId { get; set; }
    public Guid UserId { get; set; }
    public string SheetHash { get; set; } = "";
    public string Grid { get; set; } = "";
    public DateTimeOffset ReadAt { get; set; }
}

/// <summary>
/// Le score d'un CV (7 colonnes). <see cref="SourceHash"/> : ce qui est demandé ; <see cref="Result"/> : jsonb, le dernier calcul réussi avec
/// l'empreinte de ce qu'il a noté.
/// </summary>
internal abstract class CvAssessmentRecord
{
    public Guid CvId { get; set; }
    public Guid UserId { get; set; }
    public Guid? JobId { get; set; }
    public string SourceHash { get; set; } = "";
    public string? Result { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-094 : le score d'un CV adapté face à son offre.</summary>
internal sealed class TailoredCvScoreRecord : CvAssessmentRecord;

/// <summary>UC-095 : le score du CV global.</summary>
internal sealed class GlobalCvScoreRecord : CvAssessmentRecord;