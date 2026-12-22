namespace CvIa.Infrastructure.Documents.Persistence;

/// <summary>UC-041, UC-045 : le choix mémorisé d'un compte.</summary>
internal sealed class CvLayoutRecord
{
    public Guid UserId { get; set; }
    public string Template { get; set; } = "";
    public string Format { get; set; } = "";
    public bool ShowPhoto { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-048 : l'apparence choisie par un compte (police, taille, espacement, photo) ; ses couleurs sont dans <see cref="CvStyleColorsRecord"/>.</summary>
internal sealed class CvStyleRecord
{
    public Guid UserId { get; set; }
    public string Font { get; set; } = "";
    public string TextSize { get; set; } = "";
    public string Spacing { get; set; } = "";
    public string PhotoShape { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-048 : les couleurs de l'apparence (1-1 avec <see cref="CvStyleRecord"/>, règle des 7 colonnes) ; <c>null</c> : celle du modèle.</summary>
internal sealed class CvStyleColorsRecord
{
    public Guid UserId { get; set; }
    public string? Accent { get; set; }
    public string? TextColor { get; set; }
    public string? Background { get; set; }
}

/// <summary>R2 : le format proposé dans un pays (donnée de référence).</summary>
internal sealed class DocumentCountryRecord
{
    public string CountryCode { get; set; } = "";
    public string DefaultFormat { get; set; } = "";
}

/// <summary>R3 : les modèles proposés dans un pays, dans l'ordre (donnée de référence).</summary>
internal sealed class DocumentCountryTemplateRecord
{
    public string CountryCode { get; set; } = "";
    public string Template { get; set; } = "";
    public short Position { get; set; }
}