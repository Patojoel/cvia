namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-068 : une offre comparée au CV global (7 colonnes). <see cref="Score"/> : jsonb (UC-094), vide tant que la tâche n'a pas réussi.</summary>
internal sealed class OfferComparisonRecord
{
    public Guid OfferId { get; set; }
    public Guid UserId { get; set; }
    public Guid JobId { get; set; }
    public string SourceHash { get; set; } = "";
    public string? Score { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-068 : une réponse du candidat à une demande de l'offre (7 colonnes, même agrégat).</summary>
internal sealed class OfferAnswerRecord
{
    public Guid OfferId { get; set; }
    public string Demand { get; set; } = "";
    public Guid UserId { get; set; }
    public string Level { get; set; } = "";
    public string Place { get; set; } = "";
    public string Statement { get; set; } = "";
    public DateTimeOffset AnsweredAt { get; set; }
}