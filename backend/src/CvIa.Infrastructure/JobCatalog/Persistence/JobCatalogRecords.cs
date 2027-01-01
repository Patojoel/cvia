namespace CvIa.Infrastructure.JobCatalog.Persistence;

internal sealed class PreparedCountryRecord
{
    public string CountryCode { get; set; } = "";
    public short Position { get; set; }
    public DateTimeOffset? ReadySince { get; set; }
}

internal sealed class JobSourceRecord
{
    public Guid Id { get; set; }
    public string CountryCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string SiteUrl { get; set; } = "";
    public string SiteKey { get; set; } = "";
    public int Version { get; set; }
}

internal sealed class JobSourceAccessRecord
{
    public Guid SourceId { get; set; }
    public string? ListUrl { get; set; }
    public string? Mode { get; set; }
    public string? Platform { get; set; }
    public string? LinkFilter { get; set; }
    public string? RequestBody { get; set; }
    public int Revision { get; set; }
}

internal sealed class JobSourceRobotsRecord
{
    public Guid SourceId { get; set; }
    public string CheckedUrl { get; set; } = "";
    public string Verdict { get; set; } = "";
    public int? DelaySeconds { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
}

internal sealed class JobSourceTermsRecord
{
    public Guid SourceId { get; set; }
    public string Verdict { get; set; } = "";
    public string Note { get; set; } = "";
    public string ReviewerName { get; set; } = "";
    public DateTimeOffset ReviewedAt { get; set; }
}

internal sealed class JobSourceStateRecord
{
    public Guid Id { get; set; }
    public Guid SourceId { get; set; }
    public string Step { get; set; } = "";
    public string? Reason { get; set; }
    public Guid? RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
}

internal sealed class JobSourceCompletedStepRecord
{
    public Guid StateId { get; set; }
    public Guid SourceId { get; set; }
    public string Step { get; set; } = "";
    public string Outcome { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; }
}

internal sealed class TradeRecord
{
    public string Code { get; set; } = "";
    public string NameFr { get; set; } = "";
    public string NameEn { get; set; } = "";
}

internal sealed class TradeNameRecord
{
    /// <summary>Un nom rangé par l'IA, pas par les données de départ (« seed »).</summary>
    public const string Ai = "ai";

    public string NameKey { get; set; } = "";
    public string TradeCode { get; set; } = "";
    public string Origin { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
/// <summary>Un essai d'une source. <c>Preview</c> et <c>ReadCount</c> restent vides tant que la tâche n'a pas fini.</summary>
internal sealed class JobSourceTrialRecord
{
    public Guid JobId { get; set; }
    public Guid SourceId { get; set; }
    public int Revision { get; set; }
    public string? Preview { get; set; }
    public short? ReadCount { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
}