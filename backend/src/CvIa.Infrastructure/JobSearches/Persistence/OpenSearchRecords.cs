namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>UC-121 R12 : qui a obtenu quelle empreinte d'annonce.</summary>
internal sealed class ObtainedPostingRecord
{
    public Guid UserId { get; set; }
    public string Fingerprint { get; set; } = "";
    public DateTimeOffset ObtainedAt { get; set; }
}

/// <summary>UC-122 R5 : une recherche qui n'a rien trouvé.</summary>
internal sealed class EmptySearchRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string CountryCode { get; set; } = "";
    public string Job { get; set; } = "";
    public string Town { get; set; } = "";
    public DateOnly SearchedOn { get; set; }
}