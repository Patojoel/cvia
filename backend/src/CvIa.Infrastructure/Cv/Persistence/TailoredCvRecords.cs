namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-060 : un CV adapté (7 colonnes) ; son contenu est dans <see cref="TailoredCvContentRecord"/> (1-1, même agrégat).</summary>
internal sealed class TailoredCvRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    /// <summary>UC-097 : <c>null</c> pour une traduction du CV global.</summary>
    public Guid? OfferId { get; set; }
    public Guid? JobId { get; set; }
    public string Title { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-069 R9 : une étape terminée de l'adaptation, sans texte ; effacée quand le CV est prêt.</summary>
internal sealed class TailoredCvCompletedStepRecord
{
    public Guid TailoredCvId { get; set; }
    public string Step { get; set; } = "";
    public Guid UserId { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}

/// <summary>UC-069 R10 : le CV global au moment de l'adaptation et les changements faits (1-1, même agrégat).</summary>
internal sealed class TailoredCvSourceRecord
{
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public string Document { get; set; } = "";
    public int SchemaVersion { get; set; }
    public string Changes { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Le contenu d'un CV adapté prêt : document (jsonb versionné), langue, score avant et après (CVA-03), vide tant qu'il n'est pas calculé (UC-094).</summary>
internal sealed class TailoredCvContentRecord
{
    public Guid TailoredCvId { get; set; }
    public Guid UserId { get; set; }
    public string Document { get; set; } = "";
    public int SchemaVersion { get; set; }
    public string Language { get; set; } = "";
    public int? ScoreBefore { get; set; }
    public int? ScoreAfter { get; set; }
}