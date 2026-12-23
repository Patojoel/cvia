namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-065 : une version d'un CV adapté (7 colonnes) ; les 20 dernières sont gardées, en INSERT seul.</summary>
internal sealed class TailoredCvVersionRecord
{
    public Guid Id { get; set; }
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public string Document { get; set; } = "";
    public int SchemaVersion { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>UC-062 : la lettre d'un CV adapté (7 colonnes), une par CV ; son texte actuel, sa dernière tâche et son ton.</summary>
internal sealed class CoverLetterRecord
{
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public Guid JobId { get; set; }
    public string Tone { get; set; } = "";
    public string? Body { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-065 (question 4) : une version de la lettre (7 colonnes) ; les 20 dernières sont gardées, en INSERT seul.</summary>
internal sealed class CoverLetterVersionRecord
{
    public Guid Id { get; set; }
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public string Body { get; set; } = "";
    public string Tone { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}