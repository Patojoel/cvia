using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R1 et R14 : une personne a retiré une annonce. L'annonce s'efface : le journal garde son poste. Aucun contact.</summary>
public sealed record CatalogPostingRemoved(Guid PostingId, Guid? ActorId, string Title, string Reason, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    string? IAdministrativeAction.Reason => Reason;

    public string Action => "job_posting.removed";

    public string TargetId => PostingId.ToString();

    public IReadOnlyList<AuditedChange> Changes => [new AuditedChange("title", Title, null)];
}