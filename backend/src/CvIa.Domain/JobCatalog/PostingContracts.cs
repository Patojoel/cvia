using CvIa.Domain.Cv;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-103 R1 : les contrats qu'une annonce nomme, notés avec elle : choisir un contrat ne relit alors aucun texte.</summary>
public static class PostingContracts
{
    // Ce qu'une annonce écrit pour chaque contrat, en mots de CvWords (minuscules, sans accents).
    private static readonly Dictionary<string, string[]> Words = new(StringComparer.Ordinal)
    {
        ["cdi"] = ["cdi", "indeterminee", "permanent"],
        ["cdd"] = ["cdd", "determinee"],
        ["internship"] = ["stage", "stagiaire", "internship", "intern"],
        ["freelance"] = ["freelance", "independant", "prestataire"],
        ["temporary"] = ["interim", "interimaire", "temporaire", "temporary"],
    };

    /// <summary>Un contrat qu'une alerte peut vouloir et qu'une fiche peut dire.</summary>
    public static bool IsKnown(string contractType) => Words.ContainsKey(contractType);

    /// <returns>Celui de la fiche, sinon ceux que le texte nomme. Vide quand l'annonce n'en dit rien.</returns>
    public static IReadOnlyList<string> Named(string contractType, string text)
    {
        if (IsKnown(contractType))
        {
            return [contractType];
        }

        var written = CvWords.Of(text).ToHashSet(StringComparer.Ordinal);
        return [.. Words.Where(contract => contract.Value.Any(written.Contains)).Select(contract => contract.Key)];
    }
}