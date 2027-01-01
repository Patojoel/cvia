using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R1 et R7 : une personne a changé l'étape d'une source. La raison est celle qu'elle a écrite.</summary>
public sealed record JobSourceStepChanged(
    Guid SourceId, Guid? ActorId, string Before, string After, string? Reason, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "job_source.step";

    public string TargetId => SourceId.ToString();

    public IReadOnlyList<AuditedChange> Changes => [new("step", Before, After)];
}