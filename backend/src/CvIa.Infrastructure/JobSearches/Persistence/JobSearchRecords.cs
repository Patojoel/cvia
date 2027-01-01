namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>UC-096 : une recherche d'offres, insérée une fois. Son statut se lit dans la fin de sa tâche.</summary>
internal sealed class JobSearchRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Query { get; set; } = "";
    public string QueryHash { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
}

/// <summary>Une offre trouvée, insérée une fois, à son rang dans la liste. Sans <see cref="Level"/> : elle n'a pas pu être comparée au CV.</summary>
internal sealed class JobSearchResultRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid SearchId { get; set; }
    public int Position { get; set; }
    public string Posting { get; set; } = "";
    public string? Level { get; set; }
    public string Reason { get; set; } = "";
}

/// <summary>Une tâche IA d'une recherche, insérée une fois ; son statut se lit dans la fin de la tâche.</summary>
internal sealed class JobSearchTaskRecord
{
    public Guid JobId { get; set; }
    public Guid UserId { get; set; }
    public Guid SearchId { get; set; }
    public string Purpose { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
}