using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-120 R5 et R7 : rien d'inventé. Chaque champ est retrouvé dans le texte visible de la page, sinon vidé ; les dates sont calculées
/// ici. Tout ce qui sort est borné, sans caractère invisible, sans adresse web ni contact.
/// </summary>
public static partial class PostingGuard
{
    private const int MaxLine = 200;
    private const int MaxItem = 300;
    private const int MaxMissions = 20;
    private const int MaxSkills = 30;
    private const int MaxReadItems = 100;
    private const int MaxDateExtract = 100;
    private const int DeadlineReach = 40;

    public static CatalogReading Check(string url, PostingDraft draft, string pageText, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var page = $" {string.Join(' ', CatalogWords.Of(pageText))} ";
        var plain = PostingText.Plain(pageText);
        // Borné avant toute expression régulière : un bloc de page peut faire des mégaoctets.
        var deadlineText = SourceText.Clean(draft.Deadline, MaxDateExtract);
        var postedText = SourceText.Clean(draft.PostedOn, MaxDateExtract);
        var deadline = Date(deadlineText, draft, plain, today);
        var posted = Date(postedText, draft, plain, today);
        if (posted > today.AddDays(1) || (posted is not null && (posted == deadline || IsDeadline(postedText!, plain))))
        {
            posted = null;
        }

        return new CatalogReading(
            url,
            Written(draft.Title, page, MaxLine),
            Written(draft.Company, page, MaxLine),
            Written(draft.Location, page, MaxLine),
            Contract(draft.ContractType, plain),
            Written(draft.Salary, page, MaxLine),
            posted,
            deadline,
            draft.IsRemote && (draft.IsStructured || RemoteWords().IsMatch(plain)),
            draft.IsResidentsOnly && ResidentWords().IsMatch(plain),
            Items(draft.Missions, page, MaxMissions),
            Items(draft.Skills, page, MaxSkills),
            PostingText.HasContact(pageText) || Found(draft.Email, plain) || Found(draft.Phone, plain),
            !draft.IsStructured);
    }

    // Bornée deux fois : large avant d'ôter les contacts, pour que la coupe n'en laisse pas un morceau dans ce qui est gardé.
    private static string Clean(string? text, int max) =>
        SourceText.Clean(PostingText.Scrub(SourceText.Clean(text, max * 4) ?? ""), max) ?? "";

    private static string Written(string? value, string page, int max)
    {
        var clean = Clean(value, max);
        var words = CatalogWords.Of(clean);
        return words.Count > 0 && page.Contains($" {string.Join(' ', words)} ", StringComparison.Ordinal) ? clean : "";
    }

    private static IReadOnlyList<string> Items(IReadOnlyList<string>? items, string page, int max) =>
        [.. (items ?? []).Take(MaxReadItems).Select(item => Written(item, page, MaxItem)).Where(item => item.Length > 0).Distinct().Take(max)];

    private static bool Found(string? value, string plain) =>
        PostingText.Plain(SourceText.Clean(value, MaxLine)) is { Length: > 3 } wanted && plain.Contains(wanted, StringComparison.Ordinal);

    // Le bloc structuré de la page est une écriture de la page ; l'extrait de l'assistant doit se lire dans le texte.
    private static DateOnly? Date(string? extract, PostingDraft draft, string plain, DateOnly today)
    {
        var wanted = PostingText.Plain(extract);
        return wanted.Length == 0 || (!draft.IsStructured && !plain.Contains(wanted, StringComparison.Ordinal))
            ? null
            : PostingDates.Read(wanted, today, draft.Language);
    }

    // Une date limite n'est jamais une date de parution : ni l'extrait, ni ce qui le précède ne doit l'annoncer.
    private static bool IsDeadline(string extract, string plain)
    {
        var wanted = PostingText.Plain(extract);
        var at = plain.IndexOf(wanted, StringComparison.Ordinal);
        var before = at < 0 ? "" : plain[Math.Max(0, at - DeadlineReach)..at];
        return DeadlineWords().IsMatch($"{before}{wanted}");
    }

    private static string Contract(string? contract, string plain) => contract switch
    {
        "cdi" when Cdi().IsMatch(plain) => contract,
        "cdd" when Cdd().IsMatch(plain) => contract,
        "internship" when Internship().IsMatch(plain) => contract,
        "freelance" when Freelance().IsMatch(plain) => contract,
        "temporary" when Temporary().IsMatch(plain) => contract,
        _ => "",
    };

    [GeneratedRegex(@"\b(teletravail|a distance|remote|work from home|telecommute)\b")]
    private static partial Regex RemoteWords();

    [GeneratedRegex(@"\b(citizens?|residents?|citoyens?|citoyennete|permis de travail|work permit|authorized to work|legally entitled)\b")]
    private static partial Regex ResidentWords();

    [GeneratedRegex(@"(date limite|avant le|au plus tard|jusqu'au|cloture|expire|deadline|closing|closes|apply by|apply before|until)[^.]{0,30}$|^(date limite|deadline|closing)")]
    private static partial Regex DeadlineWords();

    [GeneratedRegex(@"\b(cdi|duree indeterminee|permanent)\b")]
    private static partial Regex Cdi();

    [GeneratedRegex(@"\b(cdd|duree determinee|contrat determine|fixed[- ]term)\b")]
    private static partial Regex Cdd();

    [GeneratedRegex(@"\b(stage|stagiaire|intern|internship)\b")]
    private static partial Regex Internship();

    [GeneratedRegex(@"\b(freelance|contractor|consultant independant)\b")]
    private static partial Regex Freelance();

    [GeneratedRegex(@"\b(interim|temporaire|temporary|mission)\b")]
    private static partial Regex Temporary();
}