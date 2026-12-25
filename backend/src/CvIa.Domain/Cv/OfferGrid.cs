using System.Globalization;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-094 R1 : ce qu'une offre demande, lu une seule fois. La même grille note le CV global et le CV adapté, avant et après.
/// <see cref="Years"/> : 0 si l'offre ne demande pas d'expérience ; <see cref="DiplomaLevel"/> : en années après le bac, -1 sans demande.
/// </summary>
public sealed record OfferGrid(IReadOnlyList<GridDemand> Demands, int Years, int DiplomaLevel, string DiplomaField);

/// <summary>Une demande. <see cref="Label"/> : dans la langue du CV ; <see cref="Wording"/> : avec les mots de l'offre.</summary>
public sealed record GridDemand(string Label, string Wording, string Kind, bool IsEssential);

/// <summary>Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class OfferDemandKinds
{
    public const string Mission = "mission";
    public const string Skill = "skill";
    public const string Language = "language";

    public static readonly IReadOnlyList<string> All = [Mission, Skill, Language];
}

/// <summary>R1 : ce qu'on garde de la grille lue par l'assistant. L'offre est un texte non fiable : libellés courts, sans adresse ni numéro.</summary>
public static class OfferGridRules
{
    public const int MaxDemands = 10;
    public const int MaxYears = 30;
    public const int MaxDiplomaLevel = 8;
    public const int NoDiploma = -1;
    private const int MaxLabel = 60;
    private const int MaxLabelWords = 6;
    private const int MaxWording = 120;

    /// <summary>Au-delà, un numéro de téléphone peut s'y cacher ; « ISO 9001 » reste permis.</summary>
    private const int MaxLabelDigits = 4;

    public static OfferGrid Keep(OfferGrid proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var labels = new HashSet<string>(StringComparer.Ordinal);
        var demands = new List<GridDemand>();
        foreach (var demand in proposal.Demands)
        {
            var label = SafeText.Line(demand.Label, MaxLabel, numbers: true);
            if (label.Length == 0 || label.Split(' ').Length > MaxLabelWords || label.Count(char.IsNumber) > MaxLabelDigits
                || !labels.Add(TailoredCvRules.Normalize(label)))
            {
                continue;
            }

            var wording = SafeText.Line(demand.Wording, MaxWording, numbers: true);
            demands.Add(new GridDemand(
                label, wording.Length == 0 ? label : wording,
                OfferDemandKinds.All.Contains(demand.Kind) ? demand.Kind : OfferDemandKinds.Skill, demand.IsEssential));
        }

        // Une offre où tout est « un plus » : tout compte pareil, donc autant tout tenir pour essentiel.
        var kept = demands.Take(MaxDemands).ToList();
        return new OfferGrid(
            kept.Exists(d => d.IsEssential) ? kept : kept.Select(d => d with { IsEssential = true }).ToList(),
            Math.Clamp(proposal.Years, 0, MaxYears),
            proposal.DiplomaLevel is >= 0 and <= MaxDiplomaLevel ? proposal.DiplomaLevel : NoDiploma,
            SafeText.Line(proposal.DiplomaField, MaxLabel, numbers: false));
    }
}

/// <summary>UC-068, UC-094 : une ligne écrite par l'assistant qu'on garde, ou rien : trop longue, avec une adresse, du balisage ou un nombre interdit.</summary>
internal static class SafeText
{
    public static string Line(string? text, int max, bool numbers)
    {
        var clean = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
        var refused = clean.Length > max || TailoringGuard.HasAddress(clean) || clean.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format || c is '<' or '>') || (!numbers && clean.Any(char.IsDigit));
        return refused ? "" : clean;
    }
}