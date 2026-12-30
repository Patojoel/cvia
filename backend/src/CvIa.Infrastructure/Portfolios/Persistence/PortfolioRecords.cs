namespace CvIa.Infrastructure.Portfolios.Persistence;

/// <summary>UC-101 : le portfolio du compte.</summary>
internal sealed class PortfolioRecord
{
    public Guid UserId { get; set; }
    public string Template { get; set; } = "";
    public string Headline { get; set; } = "";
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
    public int Width { get; set; }
    public int Height { get; set; }
}

/// <summary>UC-102 : une description proposée ; <see cref="Text"/> vide tant que la tâche n'a pas abouti.</summary>
internal sealed class ProjectDescriptionRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid JobId { get; set; }
    public string? Text { get; set; }
}

/// <summary>UC-109 : le style choisi ; la ligne n'existe qu'une fois l'apparence enregistrée.</summary>
internal sealed class PortfolioStyleRecord
{
    public Guid UserId { get; set; }
    public string Palette { get; set; } = "";
    public string[] HiddenSections { get; set; } = [];
}

/// <summary>UC-109 R6 : l'année et le lieu d'un projet.</summary>
internal sealed class PortfolioProjectFactsRecord
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Year { get; set; } = "";
    public string Place { get; set; } = "";
}

/// <summary>UC-110 : le site ; <see cref="PublishedAt"/> vide : hors ligne.</summary>
internal sealed class PortfolioSiteRecord
{
    public Guid UserId { get; set; }
    public string Address { get; set; } = "";
    public bool ShowsPhone { get; set; }
    public bool IsListed { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int Version { get; set; }
}