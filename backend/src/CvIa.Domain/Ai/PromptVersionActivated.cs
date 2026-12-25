using CvIa.Domain.Shared;

namespace CvIa.Domain.Ai;

/// <summary>UC-084 : un admin a changé la version utilisée d'une famille de consignes.</summary>
public sealed record PromptVersionActivated(string Family, string Before, string After, Guid? ActorId, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "prompt.version_activated";

    public string TargetId => Family;

    public IReadOnlyList<AuditedChange> Changes => [new("version", Before, After)];

    public string? Reason => null;
}