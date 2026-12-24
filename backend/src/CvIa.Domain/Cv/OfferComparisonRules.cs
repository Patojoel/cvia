using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>UC-068 : ce qu'on garde de la comparaison faite par l'assistant.</summary>
public static class OfferComparisonRules
{
    public const int MaxDemands = 8;
    public const int MaxQuestions = 6;
    private const int MaxLabel = 60;
    private const int MaxLabelWords = 6;

    /// <summary>Au-delà, un numéro de téléphone peut s'y cacher ; « ISO 9001 » reste permis.</summary>
    private const int MaxLabelDigits = 4;

    /// <summary>Chaque comparaison est un appel IA gratuit.</summary>
    public const int DailyLimit = 40;

    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    private const int MaxQuestion = 160;

    /// <summary>
    /// R1 à R3 : 8 demandes au plus, dont 6 questions. Une preuve qui ne correspond à aucune ligne du CV est ignorée (R2). Une phrase avec un
    /// nombre ou une adresse est retirée, un libellé trop long ou avec un numéro aussi : l'offre est un texte non fiable, et ils entreraient dans
    /// le CV.
    /// </summary>
    public static IReadOnlyList<OfferDemand> Keep(IReadOnlyList<OfferDemandProposal> proposals, CvDocument cv)
    {
        ArgumentNullException.ThrowIfNull(proposals);
        var known = CvLines.Of(cv).Select(line => line.Id).ToHashSet(StringComparer.Ordinal);
        var labels = new HashSet<string>(StringComparer.Ordinal);
        var demands = new List<OfferDemand>();
        foreach (var proposal in proposals)
        {
            var label = Safe(proposal.Label, MaxLabel, numbers: true);
            if (label.Length == 0 || label.Split(' ').Length > MaxLabelWords || label.Count(char.IsDigit) > MaxLabelDigits || !labels.Add(TailoredCvRules.Normalize(label)))
            {
                continue;
            }

            if (proposal.Evidence.FirstOrDefault(known.Contains) is { } evidence)
            {
                var (section, place) = CvLines.PlaceOf(cv, evidence);
                demands.Add(new OfferDemand(label, section, place, "", "", ""));
            }
            else if (demands.Count(d => !d.IsFound) < MaxQuestions)
            {
                demands.Add(new OfferDemand(
                    label, "", "", Safe(proposal.Question, MaxQuestion, numbers: false), Safe(proposal.Statement, CvDocumentRules.ShortText, numbers: false),
                    Safe(proposal.HelpStatement, CvDocumentRules.ShortText, numbers: false)));
            }
        }

        return demands.Take(MaxDemands).ToList();
    }

    public static void CheckDailyLimit(int comparisonsInWindow)
    {
        if (comparisonsInWindow >= DailyLimit)
        {
            throw new OfferComparisonDailyLimit();
        }
    }

    /// <summary>R8.</summary>
    public static bool IsFar(IReadOnlyList<OfferDemand> demands)
    {
        ArgumentNullException.ThrowIfNull(demands);
        var found = demands.Count(d => d.IsFound);
        return demands.Count - found >= 3 && found * 3 < demands.Count;
    }

    private static string Safe(string text, int max, bool numbers)
    {
        var clean = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
        var refused = clean.Length > max || TailoringGuard.HasAddress(clean) || clean.Any(c => char.IsControl(c) || c is '<' or '>') || (!numbers && clean.Any(char.IsDigit));
        return refused ? "" : clean;
    }
}