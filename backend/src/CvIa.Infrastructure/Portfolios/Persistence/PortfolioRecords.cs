namespace CvIa.Infrastructure.Portfolios.Persistence;

/// <summary>UC-101 : le portfolio du compte.</summary>
internal sealed class PortfolioRecord
{
    public Guid UserId { get; set; }
    public string Template { get; set; } = "";
    public string Intro { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

internal sealed class PortfolioProjectRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string Role { get; set; } = "";
    public string Description { get; set; } = "";
    public string[] Links { get; set; } = [];
}

/// <summary>Une image WebP d'un projet, refaite par le serveur.</summary>
internal sealed class PortfolioImageRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ProjectId { get; set; }
    public int Position { get; set; }
    public byte[] Content { get; set; } = [];
}

/// <summary>UC-102 : une description proposée ; <see cref="Text"/> vide tant que la tâche n'a pas abouti.</summary>
internal sealed class ProjectDescriptionRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid JobId { get; set; }
    public string? Text { get; set; }
}