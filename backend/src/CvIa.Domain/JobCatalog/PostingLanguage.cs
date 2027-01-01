namespace CvIa.Domain.JobCatalog;

/// <summary>
/// La langue d'une annonce, lue dans ses petits mots. Beaucoup de sites français se déclarent en anglais, le réglage d'usine de leur
/// logiciel : ce qu'un site dit de lui-même ne sert que si le texte est trop court.
/// </summary>
public static class PostingLanguage
{
    private const int Enough = 4;

    private static readonly HashSet<string> French =
        ["le", "la", "les", "des", "du", "et", "une", "pour", "avec", "est", "sur", "au", "aux", "par", "vos", "nos", "qui"];

    private static readonly HashSet<string> English =
        ["the", "and", "of", "for", "with", "to", "you", "your", "our", "we", "in", "is", "are", "will", "be", "from"];

    /// <param name="text">Le texte de l'annonce.</param>
    /// <param name="said">La langue que le site ou l'IA donne.</param>
    /// <returns><c>fr</c> ou <c>en</c>.</returns>
    public static string Of(string text, string? said)
    {
        var (french, english) = (0, 0);
        foreach (var word in CatalogWords.Of(text))
        {
            french += French.Contains(word) ? 1 : 0;
            english += English.Contains(word) ? 1 : 0;
        }

        return french >= Enough && french > 2 * english ? "fr"
            : english >= Enough && english > 2 * french ? "en"
            : said is "en" ? "en" : "fr";
    }
}