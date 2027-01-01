namespace CvIa.Domain.JobCatalog;

/// <summary>Les étapes d'une source (UC-119), un contrat repris par la base.</summary>
public static class SourceSteps
{
    public const string ToCheck = "to_check";
    public const string Active = "active";
    public const string Stopped = "stopped";
    public const string Broken = "broken";
    public const string Discarded = "discarded";

    public static readonly IReadOnlyList<string> All = [ToCheck, Active, Stopped, Broken, Discarded];
}