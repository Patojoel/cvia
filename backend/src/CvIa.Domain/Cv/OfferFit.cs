namespace CvIa.Domain.Cv;

/// <summary>UC-096 R6 : ce que l'assistant lit d'une offre trouvée pour la comparer au CV.</summary>
public sealed record OfferBrief(string Title, string Company, string Text);

/// <summary>Ce que l'assistant dit d'une offre (<paramref name="Offer"/> : son rang dans la liste), avec les lignes du CV qui le montrent.</summary>
public sealed record OfferFitVerdict(int Offer, string Level, string Reason, IReadOnlyList<string> Evidence);

/// <summary>Le niveau gardé et sa raison, vide si celle de l'assistant n'est pas sûre.</summary>
public sealed record OfferFit(string Level, string Reason);

/// <summary>Stocké en base : un contrat qui ne se renomme pas. Du plus proche au plus éloigné.</summary>
public static class OfferFitLevels
{
    public const string VeryClose = "very_close";
    public const string Close = "close";
    public const string Far = "far";

    public static readonly IReadOnlyList<string> All = [VeryClose, Close, Far];

    /// <summary>L'ordre d'affichage ; sans niveau, à la fin.</summary>
    public static int RankOf(string? level) => level switch
    {
        VeryClose => 0,
        Close => 1,
        Far => 2,
        _ => 3,
    };
}

/// <summary>
/// UC-096 R6 : une offre proche l'est par une ligne du CV. Sans ligne réelle citée, elle descend d'un niveau ; « très proche » demande un poste
/// ou une mission, pas seulement une compétence. L'annonce est un texte non fiable : une raison qui donne un nombre absent du CV et de
/// l'offre, un numéro ou une messagerie n'est pas montrée.
/// </summary>
public static class OfferFitRules
{
    public const int MaxReason = 160;

    /// <summary>« 3 ans », « 2 500 » passent ; un numéro de téléphone, non.</summary>
    private const int MaxDigits = 4;

    private static readonly string[] Messengers = ["whatsapp", "telegram"];

    /// <summary>Le jugement de chaque offre, dans l'ordre des offres ; <c>null</c> si l'assistant n'en a rien dit d'utilisable.</summary>
    public static IReadOnlyList<OfferFit?> Keep(CvDocument cv, IReadOnlyList<OfferBrief> offers, IReadOnlyList<OfferFitVerdict> verdicts)
    {
        ArgumentNullException.ThrowIfNull(cv);
        var lines = CvLines.Of(cv);
        var ids = lines.Select(line => line.Id).ToHashSet(StringComparer.Ordinal);
        var written = string.Join('\n', lines.Select(line => line.Text));
        return offers.Select((offer, index) =>
        {
            var verdict = verdicts.FirstOrDefault(v => v.Offer == index);
            if (verdict is null || !OfferFitLevels.All.Contains(verdict.Level))
            {
                return null;
            }

            var reason = SafeText.Line(verdict.Reason, MaxReason, numbers: true);
            var isUnsafe = reason.Count(char.IsNumber) > MaxDigits || Messengers.Any(name => reason.Contains(name, StringComparison.OrdinalIgnoreCase))
                || CvFacts.AddsNumbers($"{written}\n{offer.Title}\n{offer.Text}", reason);
            return new OfferFit(LevelOf(verdict, ids), isUnsafe ? "" : reason);
        }).ToList();
    }

    // « T0 » et « M0.1 » : un intitulé ou une mission (CvLines).
    private static string LevelOf(OfferFitVerdict verdict, HashSet<string> ids)
    {
        var evidence = verdict.Evidence.Where(ids.Contains).ToList();
        var isProved = verdict.Level == OfferFitLevels.VeryClose ? evidence.Exists(id => id[0] is 'T' or 'M') : evidence.Count > 0;
        return isProved ? verdict.Level : OneBelow(verdict.Level);
    }

    private static string OneBelow(string level) => level == OfferFitLevels.VeryClose ? OfferFitLevels.Close : OfferFitLevels.Far;
}