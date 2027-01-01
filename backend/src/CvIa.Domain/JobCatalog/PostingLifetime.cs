namespace CvIa.Domain.JobCatalog;

/// <summary>UC-120 R10 : jusqu'à quel jour une annonce est ouverte.</summary>
public static class PostingLifetime
{
    private const int AfterPosting = 60;
    private const int AfterFirstReading = 30;

    /// <summary>Une date limite plus lointaine n'est pas crue : l'annonce ne partirait jamais.</summary>
    private const int LongestDeadline = 180;

    public static DateOnly VisibleUntil(DateOnly? deadline, DateOnly? postedOn, DateOnly firstSeenOn) =>
        (deadline is { } end && end > firstSeenOn.AddDays(LongestDeadline) ? firstSeenOn.AddDays(LongestDeadline) : deadline)
        ?? postedOn?.AddDays(AfterPosting) ?? firstSeenOn.AddDays(AfterFirstReading);
}