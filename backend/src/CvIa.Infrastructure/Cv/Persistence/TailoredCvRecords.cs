namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-060 : un CV adapté (7 colonnes) ; son contenu est dans <see cref="TailoredCvContentRecord"/> (1-1, même agrégat).</summary>
internal sealed class TailoredCvRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid OfferId { get; set; }
    public Guid? JobId { get; set; }
    public string Title { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>Le contenu d'un CV adapté prêt : document (jsonb versionné), langue, score avant et après (CVA-03).</summary>
internal sealed class TailoredCvContentRecord
{
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public string Document { get; set; } = "";
    public int SchemaVersion { get; set; }
    public string Language { get; set; } = "";
    public int ScoreBefore { get; set; }
    public int ScoreAfter { get; set; }
}