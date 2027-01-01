namespace CvIa.Infrastructure.JobCatalog.Persistence;

internal sealed class SourceReadingRecord
{
    public Guid Id { get; set; }
    public Guid SourceId { get; set; }
    public DateOnly Night { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
}

internal sealed class SourceReadingCompletedStepRecord
{
    public Guid ReadingId { get; set; }
    public string Outcome { get; set; } = "";
    public string? Reason { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}

internal sealed class SourceReadingCountRecord
{
    public Guid ReadingId { get; set; }
    public string Kind { get; set; } = "";
    public int Number { get; set; }
}

internal sealed class SourcePageRecord
{
    public Guid Id { get; set; }
    public Guid SourceId { get; set; }
    public string Url { get; set; } = "";
    public string ListHash { get; set; } = "";
    public DateOnly? ListedOn { get; set; }
    public DateOnly FirstSeenOn { get; set; }
    public DateOnly LastSeenOn { get; set; }
}

internal sealed class SourcePageReadingRecord
{
    public Guid PageId { get; set; }
    public DateOnly Night { get; set; }
    public string ListHash { get; set; } = "";
    public string? ContentHash { get; set; }
    public string Outcome { get; set; } = "";
    public string? Reason { get; set; }
    public Guid? PostingId { get; set; }
}

/// <summary>La petite table de recherche : des colonnes courtes seulement.</summary>
internal sealed class JobPostingRecord
{
    public Guid Id { get; set; }
    public string CountryCode { get; set; } = "";
    public bool IsRemote { get; set; }
    public bool ResidentsOnly { get; set; }
    public string[] SearchWords { get; set; } = [];
    public DateOnly? PostedOn { get; set; }
    public DateOnly VisibleUntil { get; set; }
}

/// <summary><c>Sheet</c> : la fiche, sans contact.</summary>
internal sealed class JobPostingContentRecord
{
    public Guid PostingId { get; set; }
    public string Sheet { get; set; } = "";
    public string Body { get; set; } = "";
    public string? Salary { get; set; }
    public DateOnly AddedOn { get; set; }
}

/// <summary>Les données d'un recruteur : à part, effacées avec l'annonce (UC-120 R15).</summary>
internal sealed class JobPostingContactRecord
{
    public Guid PostingId { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

internal sealed class JobPostingFingerprintRecord
{
    public string Fingerprint { get; set; } = "";
    public Guid PostingId { get; set; }
}

internal sealed class RemovedPostingRecord
{
    public string Fingerprint { get; set; } = "";
    public DateTimeOffset RemovedAt { get; set; }
}