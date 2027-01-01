using System.Globalization;

using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R1 : une liste a été importée. Le journal garde le pays et trois nombres, jamais le contenu du fichier.</summary>
public sealed record JobSourcesImported(
    string CountryCode, Guid? ActorId, int Added, int Known, int WithoutAddress, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "job_sources.imported";

    public string TargetId => CountryCode;

    public string? Reason => null;

    public IReadOnlyList<AuditedChange> Changes =>
        [Count("added", Added), Count("known", Known), Count("withoutAddress", WithoutAddress)];

    private static AuditedChange Count(string field, int value) => new(field, null, value.ToString(CultureInfo.InvariantCulture));
}