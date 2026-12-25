using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>Un texte du CV à traduire. <see cref="Kind"/> (« mission », « degree »…) aide l'assistant à choisir le bon mot.</summary>
public sealed record TranslatableText(int Index, string Kind, string Text);

/// <summary>La traduction du texte <see cref="Index"/>.</summary>
public sealed record TranslatedText(int Index, string Text);

/// <summary>
/// UC-097 : ce qui se traduit dans un CV, et le contrôle de ce qui revient. L'assistant ne reçoit que des textes numérotés : le nombre de
/// postes, les noms, les entreprises, les écoles, les dates et les contacts viennent toujours de l'original (R2, R5 du PRD).
/// </summary>
public static class CvTranslationRules
{
    private static readonly string[] Sentences = ["summary", "mission", "project", "volunteering"];

    /// <summary>R1 : le prix d'une traduction (PRD §5).</summary>
    public const int Credits = 2;

    /// <summary>R4 : le CV est déjà dans la langue demandée.</summary>
    public static string CheckLanguage(string current, string requested) =>
        TailoredCvRules.Language(requested) == current ? throw new CvAlreadyInLanguage() : requested;

    /// <summary>R3 : « Comptable · Sotrac (EN) », 60 caractères au plus. Sans titre : « CV (EN) ».</summary>
    public static string TitleOf(string title, string language)
    {
        var mark = language == "en" ? " (EN)" : " (FR)";
        var plain = title.Trim();
        foreach (var known in new[] { " (EN)", " (FR)" })
        {
            plain = plain.EndsWith(known, StringComparison.Ordinal) ? plain[..^known.Length].TrimEnd() : plain;
        }

        var room = TailoredCv.MaxTitle - mark.Length;
        return (plain.Length == 0 ? "CV" : plain.Length > room ? plain[..room].TrimEnd() : plain) + mark;
    }

    /// <summary>Les textes à traduire, numérotés dans l'ordre du CV ; les textes vides n'y sont pas.</summary>
    public static IReadOnlyList<TranslatableText> TextsOf(CvDocument cv)
    {
        var texts = new List<TranslatableText>();
        Walk(cv, (kind, text) =>
        {
            if (text.Trim().Length > 0)
            {
                texts.Add(new TranslatableText(texts.Count, kind, text));
            }

            return text;
        });
        return texts;
    }

    /// <summary>
    /// Les textes absents, vides, dont un nombre a changé ou qui disent ce que l'original ne dit pas (R4 : <see cref="AddsFacts"/>).
    /// <paramref name="allowsLostNumbers"/> : à la seconde lecture, « 3e année » devenu « third year » est accepté ; un nombre ajouté ne
    /// l'est jamais.
    /// </summary>
    public static IReadOnlyList<TranslatableText> Unfaithful(CvDocument cv, IReadOnlyList<TranslatedText> translated, bool allowsLostNumbers)
    {
        var known = ByIndex(translated);
        var words = TailoringGuard.WordsOf(TailoredCvRules.FactsOf(cv));
        return TextsOf(cv).Where(text =>
            !known.TryGetValue(text.Index, out var written)
            || CvFacts.AddsNumbers(text.Text, written)
            || AddsFacts(text, written, words)
            || (!allowsLostNumbers && CvFacts.AddsNumbers(written, text.Text))).ToList();
    }

    /// <summary>
    /// Le CV traduit : la même forme, les mêmes faits, les textes de l'assistant. Un texte infidèle, trop long ou resté dans l'autre langue
    /// refuse la sortie (nouvelle tentative, puis remboursement).
    /// </summary>
    public static CvDocument Apply(CvDocument cv, IReadOnlyList<TranslatedText> translated, string language)
    {
        if (Unfaithful(cv, translated, allowsLostNumbers: true).Count > 0)
        {
            throw new AiOutputRejected();
        }

        var known = ByIndex(translated);
        var next = 0;
        var document = Walk(cv, (kind, text) => text.Trim().Length == 0 ? text : Fit(kind, known[next++]));
        if (CvLanguages.Of(document, language) != language)
        {
            throw new AiOutputRejected();
        }

        try
        {
            return CvDocumentRules.Validate(document);
        }
        catch (CvDocumentInvalid)
        {
            throw new AiOutputRejected();
        }
    }

    /// <summary>
    /// Un lien, un outil, un sigle, un niveau de diplôme ou une durée absents de l'original. Dans une phrase, pas plus de noms nouveaux que
    /// l'original n'en a (« Ministère des Finances », « Ministry of Finance ») ; dans un titre, où l'anglais met des majuscules partout, seule la
    /// parenthèse ajoutée est contrôlée.
    /// </summary>
    private static bool AddsFacts(TranslatableText text, string written, HashSet<string> cvWords)
    {
        var isSentence = Sentences.Contains(text.Kind);
        return TailoringGuard.AddsAddress(text.Text, written)
            || WrittenTexts.HasForeignDigits(written)
            || WrittenTexts.AddsDiploma(text.Text, written)
            || WrittenTexts.AddsDuration(text.Text, written)
            || TailoringGuard.UnknownTools(cvWords, written).Any(word => !WrittenTexts.IsDiplomaWord(word))
            || (isSentence
                ? UnknownNames(written, cvWords) > WrittenTexts.Names(text.Text).Count()
                : written.IndexOf('(', StringComparison.Ordinal) is >= 0 and var at && !text.Text.Contains('(', StringComparison.Ordinal)
                    && UnknownNames(written[at..], cvWords) > 0);
    }

    private static int UnknownNames(string written, HashSet<string> cvWords) =>
        WrittenTexts.Names(written).Count(name => !cvWords.Contains(name.ToLowerInvariant()));

    /// <summary>
    /// Un intitulé traduit peut dépasser la place d'un champ court (un diplôme et son explication) : sans sa parenthèse, sinon coupé au mot.
    /// </summary>
    private static string Fit(string kind, string written)
    {
        if (Sentences.Contains(kind) || written.Length <= CvDocumentRules.ShortText)
        {
            return written;
        }

        var bracket = written.LastIndexOf(" (", StringComparison.Ordinal);
        var plain = bracket > 0 ? written[..bracket] : written;
        if (plain.Length <= CvDocumentRules.ShortText)
        {
            return plain;
        }

        var space = plain.LastIndexOf(' ', CvDocumentRules.ShortText);
        return plain[..(space > 0 ? space : CvDocumentRules.ShortText)].TrimEnd();
    }

    // Un numéro rendu deux fois garde sa première traduction ; une traduction vide ne compte pas.
    private static Dictionary<int, string> ByIndex(IReadOnlyList<TranslatedText> translated) => translated
        .Where(text => text.Text.Trim().Length > 0)
        .GroupBy(text => text.Index)
        .ToDictionary(group => group.Key, group => group.First().Text.Trim());

    /// <summary>Passe sur chaque texte traduisible, toujours dans le même ordre ; tout le reste du document est recopié.</summary>
    private static CvDocument Walk(CvDocument cv, Func<string, string, string> visit)
    {
        var identity = cv.Identity with
        {
            Headline = visit("headline", cv.Identity.Headline),
            City = visit("place", cv.Identity.City),
            Nationality = visit("nationality", cv.Identity.Nationality),
            MaritalStatus = visit("marital_status", cv.Identity.MaritalStatus),
        };
        return cv with
        {
            Identity = identity,
            Summary = visit("summary", cv.Summary),
            Experiences = cv.Experiences.Select(job => job with
            {
                Title = visit("job_title", job.Title),
                City = visit("place", job.City),
                Missions = job.Missions.Select(mission => visit("mission", mission)).ToList(),
            }).ToList(),
            Educations = cv.Educations.Select(education => education with
            {
                Degree = visit("degree", education.Degree),
                City = visit("place", education.City),
            }).ToList(),
            Skills = cv.Skills.Select(skill => visit("skill", skill)).ToList(),
            Languages = cv.Languages.Select(spoken => new CvLanguage(visit("language", spoken.Name), visit("language_level", spoken.Level))).ToList(),
            Projects = cv.Projects.Select(project => project with { Description = visit("project", project.Description) }).ToList(),
            Volunteering = cv.Volunteering.Select(volunteering => volunteering with
            {
                Role = visit("role", volunteering.Role),
                Description = visit("volunteering", volunteering.Description),
            }).ToList(),
            Interests = cv.Interests.Select(interest => visit("interest", interest)).ToList(),
            Referees = cv.Referees.Select(referee => referee with { Role = visit("role", referee.Role) }).ToList(),
        };
    }
}