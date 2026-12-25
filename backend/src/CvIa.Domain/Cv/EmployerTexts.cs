using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// Ce qu'un texte adressé à l'employeur peut reprendre de l'annonce : son titre, son entreprise et son lieu. <see cref="Skills"/> : ce
/// qu'elle demande, que le texte n'attribue au candidat que si son CV le montre.
/// </summary>
public sealed record OfferMention(string Title, string Company, string Place, IReadOnlyList<string> Skills)
{
    public static OfferMention None { get; } = new("", "", "", []);
}

/// <summary>
/// UC-062 R1, UC-098 R2 : une lettre ou un message ne dit du candidat que ce que dit son CV. L'annonce est écrite par un inconnu : elle ne
/// peut ni prêter une compétence, un diplôme ou une durée au candidat, ni glisser un lien ou un numéro dans ce qu'il envoie.
/// </summary>
public static partial class EmployerTexts
{
    public static bool IsFaithful(string written, string cvFacts, OfferMention offer)
    {
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(cvFacts);
        ArgumentNullException.ThrowIfNull(offer);
        if (WrittenTexts.HasContact(written))
        {
            return false;
        }

        // Le titre et l'entreprise cités tels quels peuvent contenir un nombre (« Agent niveau 2 ») ; seuls, ces nombres ne prouvent rien.
        var title = Title(offer.Title);
        var own = Without(Without(written, title), offer.Company);
        return !CvFacts.AddsNumbers(cvFacts, own)
            && !CoverLetterRules.AddsNames($"{cvFacts}\n{title}\n{offer.Company}\n{offer.Place}", written)
            && !WrittenTexts.AddsDiploma(cvFacts, own)
            && !WrittenTexts.AddsDuration(cvFacts, own)
            && !ClaimsMissingSkill(own, cvFacts, offer.Skills);
    }

    /// <summary>Le titre d'une annonce sans lien, adresse ni numéro : il part dans l'objet et le corps du message.</summary>
    public static string Title(string offerTitle) => WrittenTexts.WithoutContacts(offerTitle);

    /// <summary>Les compétences demandées que le CV montre : les seules à confier à l'assistant.</summary>
    public static IReadOnlyList<string> ShownSkills(string cvFacts, IReadOnlyList<string> skills) =>
        [.. skills.Where(skill => CvWords.Says(cvFacts, skill))];

    // « Je maîtrise la fiscalité » quand le CV n'en parle pas ; « votre service de fiscalité » reste permis.
    private static bool ClaimsMissingSkill(string written, string cvFacts, IReadOnlyList<string> skills)
    {
        var missing = skills.Where(skill => !CvWords.Says(cvFacts, skill)).ToList();
        return missing.Count > 0 && Sentence().Split(written)
            .Where(sentence => Claim().IsMatch(WrittenTexts.Plain(sentence)))
            .Any(sentence => missing.Exists(skill => TailoringGuard.Mentions(sentence, skill)));
    }

    private static string Without(string text, string quoted) =>
        quoted.Trim().Length < 2 ? text : text.Replace(quoted.Trim(), " ", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"(?<=[.!?\n])\s+")]
    private static partial Regex Sentence();

    [GeneratedRegex(@"maitris|competen|expert|experience|connais|formation|\bforme|diplom|pratique|\bsais\b|titulaire|master|skill|proficien|\bknow|trained|qualified|\bused?\b|utilise")]
    private static partial Regex Claim();
}