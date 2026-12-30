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

    /// <summary>UC-099 : le modèle européen, demandé par des institutions et des universités d'Europe.</summary>
    public const string Europass = "europass";

    public static IReadOnlyList<string> All { get; } = [AfricaFr, AfricaEn, France, Canada, Usa, Europass];

    public static bool IsKnown(string format) => All.Contains(format);

    /// <summary>Le candidat veut sa photo et l'usage de la région ne l'interdit pas.</summary>
    public static bool ShowsPhoto(string format, bool showPhoto) => showPhoto && format is not (Canada or Usa);

    /// <summary>Ce que le format montre du CV. <paramref name="showPhoto"/> : le choix du candidat, ignoré là où l'usage l'interdit.</summary>
    public static CvPrintable Apply(CvDocument document, string format, bool showPhoto, bool hasPhoto)
    {
        var identity = format switch
        {
            AfricaFr => document.Identity,
            // Date de naissance et nationalité y sont facultatives ; la situation familiale n'y figure pas.
            Europass => document.Identity with { MaritalStatus = "" },
            _ => document.Identity with { BirthDate = "", Nationality = "", MaritalStatus = "" },
        };
        var shown = document with { Identity = identity, Referees = format == AfricaEn ? document.Referees : [] };
        var photo = hasPhoto && ShowsPhoto(format, showPhoto);
        var summaryTitle = format switch
        {
            Usa => CvSummaryTitle.Summary,
            Europass => CvSummaryTitle.AboutMe,
            _ => CvSummaryTitle.Profile,
        };
        return new CvPrintable(shown, photo, summaryTitle, format == Europass ? CvSectionOrder.Europass : CvSectionOrder.Usual);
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
    AboutMe,
}

/// <summary>UC-099 : le modèle européen commence par les informations personnelles et met les langues avant les compétences.</summary>
public enum CvSectionOrder
{
    Usual,
    Europass,
}

/// <summary>Le CV tel que le format le montre : les informations que le format cache sont retirées de cette copie seulement.</summary>
public sealed record CvPrintable(
    CvDocument Document, bool ShowsPhoto, CvSummaryTitle SummaryTitle, CvSectionOrder Order = CvSectionOrder.Usual);