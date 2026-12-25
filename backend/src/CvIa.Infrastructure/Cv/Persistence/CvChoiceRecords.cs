namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-039 : un métier proposé dans un pays et une langue, avec ses tâches et ses atouts à cocher.</summary>
internal sealed class OccupationRecord
{
    public string CountryCode { get; set; } = "";
    public string Language { get; set; } = "";
    public short Position { get; set; }
    public string Title { get; set; } = "";
    public string? FeminineTitle { get; set; }
    public string[] Tasks { get; set; } = [];
    public string[] Skills { get; set; } = [];
}

/// <summary>UC-039 : une liste de réponses proposées (<c>cities</c>, <c>degrees</c> ou <c>languages</c>), dans l'ordre d'affichage.</summary>
internal sealed class CvChoiceListRecord
{
    public string CountryCode { get; set; } = "";
    public string Language { get; set; } = "";
    public string Kind { get; set; } = "";
    public string[] Choices { get; set; } = [];
}

/// <summary>UC-093 : les propositions de l'assistant pour un métier, un pays et une langue, gardées pour tous.</summary>
internal sealed class OccupationSuggestionRecord
{
    public string CountryCode { get; set; } = "";
    public string Language { get; set; } = "";
    public string TitleKey { get; set; } = "";
    public string[] Tasks { get; set; } = [];
    public string[] Skills { get; set; } = [];
    public string[] Degrees { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}