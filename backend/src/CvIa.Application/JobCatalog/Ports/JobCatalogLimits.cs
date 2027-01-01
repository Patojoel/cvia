namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Les bornes réglées et vérifiées au démarrage (section <c>JobCatalog</c>).</summary>
public sealed record JobCatalogLimits(
    TimeSpan TrialDuration, int MaxTrialsPerDay, int MinActiveSources, int MinOpenPostings, int MaxAiReadingsPerNight, string TimeZone);