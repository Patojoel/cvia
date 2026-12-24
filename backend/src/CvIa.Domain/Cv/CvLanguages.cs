namespace CvIa.Domain.Cv;

/// <summary>UC-068 : la langue dans laquelle un CV est écrit, pour y ajouter une phrase dans la même langue.</summary>
public static class CvLanguages
{
    private static readonly HashSet<string> French = ["les", "des", "une", "pour", "avec", "dans", "sur", "aux", "par", "chez", "que", "je", "du", "et", "au"];
    private static readonly HashSet<string> English = ["the", "and", "for", "with", "from", "of", "to", "by", "at", "about", "new", "helped", "handled", "managed"];

    /// <summary>« fr » ou « en », d'après les petits mots du résumé et des missions ; <paramref name="fallback"/> si rien ne tranche.</summary>
    public static string Of(CvDocument cv, string fallback)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return Of(cv.Experiences.SelectMany(job => job.Missions).Append(cv.Summary), fallback);
    }

    /// <summary>Aucun de ces textes n'est clairement dans l'autre langue.</summary>
    public static bool IsWrittenIn(string language, IEnumerable<string> texts) => texts.All(text => Of([text], language) == language);

    public static string Of(IEnumerable<string> texts, string fallback)
    {
        var words = texts
            .SelectMany(text => text.ToLowerInvariant().Split([' ', '\'', '’', ',', '.', '\n'], StringSplitOptions.RemoveEmptyEntries))
            .ToList();
        var french = words.Count(French.Contains);
        var english = words.Count(English.Contains);
        return french == english ? fallback : french > english ? "fr" : "en";
    }
}