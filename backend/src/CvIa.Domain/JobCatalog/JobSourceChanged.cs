using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R1 : l'accès, les conditions ou le verdict robots d'une source ont changé. Ni page, ni note.</summary>
public sealed record JobSourceChanged(Guid SourceId, Guid? ActorId, IReadOnlyList<AuditedChange> Changes, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "job_source.changed";

    public string TargetId => SourceId.ToString();

    public string? Reason => null;
}