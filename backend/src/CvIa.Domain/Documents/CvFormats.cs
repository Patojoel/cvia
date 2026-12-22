using CvIa.Domain.Cv;

namespace CvIa.Domain.Documents;

/// <summary>
/// UC-045 R2 : un format suit les usages d'une région. Il décide de ce qui s'affiche (photo, informations personnelles, référents, titre
/// du résumé) ; le modèle (<see cref="CvTemplates"/>) décide du style. Le format proposé à un compte est réglé en base par pays.
/// </summary>
public static class CvFormats
{
    public const string AfricaFr = "africa_fr";
    public const string AfricaEn = "africa_en";
    public const string France = "france";
    public const string Canada = "canada";
    public const string Usa = "usa";

    public static IReadOnlyList<string> All { get; } = [AfricaFr, AfricaEn, France, Canada, Usa];

    public static bool IsKnown(string format) => All.Contains(format);

    /// <summary>Ce que le format montre du CV. <paramref name="showPhoto"/> : le choix du candidat, ignoré là où l'usage l'interdit.</summary>
    public static CvPrintable Apply(CvDocument document, string format, bool showPhoto, bool hasPhoto)
    {
        var personalDetails = format == AfricaFr;
        var identity = personalDetails
            ? document.Identity
            : document.Identity with { BirthDate = "", Nationality = "", MaritalStatus = "" };
        var shown = document with { Identity = identity, Referees = format == AfricaEn ? document.Referees : [] };
        var photo = showPhoto && hasPhoto && format is not (Canada or Usa);
        return new CvPrintable(shown, photo, format == Usa ? CvSummaryTitle.Summary : CvSummaryTitle.Profile);
    }
}

/// <summary>Les modèles de mise en page (UC-041) ; ceux d'un pays sont réglés en base.</summary>
public static class CvTemplates
{
    public const string Classic = "classic";
    public const string Modern = "modern";
    public const string Compact = "compact";
    public const string Elegant = "elegant";

    public static IReadOnlyList<string> All { get; } = [Classic, Modern, Compact, Elegant];

    public static bool IsKnown(string template) => All.Contains(template);
}

public enum CvSummaryTitle
{
    Profile,
    Summary,
}

/// <summary>Le CV tel que le format le montre : les informations que le format cache sont retirées de cette copie seulement.</summary>
public sealed record CvPrintable(CvDocument Document, bool ShowsPhoto, CvSummaryTitle SummaryTitle);