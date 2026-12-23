using System.Globalization;
using System.Text;

using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-060 R3 (R5 du PRD) : le CV adapté sélectionne, réordonne et reformule le CV global, sans rien inventer. Les faits (identité, postes,
/// entreprises, dates, diplômes, écoles, années) sont toujours repris du CV global ; un poste ou un diplôme absent du CV global refuse la
/// sortie (<see cref="AiOutputRejected"/> : nouvelle tentative, puis remboursement) ; une compétence absente est retirée ; un texte réécrit qui ajoute un nombre est remplacé par le texte d'origine.
/// </summary>
public static class TailoredCvRules
{
    public const int Credits = 3;
    public static readonly IReadOnlyList<string> Languages = ["fr", "en"];

    public static string Language(string language) =>
        Languages.Contains(language) ? language : throw new TailoredCvLanguageInvalid();

    public static CvDocument KeepFacts(CvDocument global, CvDocument proposal)
    {
        ArgumentNullException.ThrowIfNull(global);
        ArgumentNullException.ThrowIfNull(proposal);
        var facts = FullText(global);

        var experiences = proposal.Experiences.Count == 0
            ? global.Experiences
            : proposal.Experiences.Select(written =>
            {
                var known = global.Experiences.FirstOrDefault(e => Same(e.Company, written.Company) && Same(e.Start, written.Start))
                    ?? throw new AiOutputRejected();
                var missions = Lines(written.Missions);
                var keep = missions.Count is > 0 and <= CvDocumentRules.MaxMissions
                    && !CvFacts.AddsNumbers(string.Join("\n", known.Missions) + "\n" + facts, string.Join("\n", missions));
                return known with { Title = Text(known.Title, written.Title, facts, CvDocumentRules.ShortText), Missions = keep ? missions : known.Missions };
            }).ToList();

        var educations = proposal.Educations.Count == 0
            ? global.Educations
            : proposal.Educations.Select(written =>
                global.Educations.FirstOrDefault(e => Same(e.School, written.School) && Same(e.Year, written.Year)) is { } known
                    ? known with { Degree = Text(known.Degree, written.Degree, facts, CvDocumentRules.ShortText) }
                    : throw new AiOutputRejected()).ToList();

        var globalSkills = global.Skills.GroupBy(Normalize).ToDictionary(group => group.Key, group => group.First());
        var skills = proposal.Skills
            .Select(skill => globalSkills.GetValueOrDefault(Normalize(skill)))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return global with
        {
            Identity = global.Identity with { Headline = Text(global.Identity.Headline, proposal.Identity.Headline, facts, CvDocumentRules.ShortText) },
            Summary = Text(global.Summary, proposal.Summary, facts, CvDocumentRules.LongText),
            Experiences = experiences,
            Educations = educations,
            Skills = skills.Count == 0 ? global.Skills : skills,
        };
    }

    /// <summary>
    /// UC-067 R2 : recopie dans le CV adapté les ajouts et changements du CV global, sans IA et sans réécrire le reste. L'identité vient du
    /// CV global (le titre du CV adapté reste) ; un poste ou un diplôme connu garde son texte adapté et prend les faits du CV global ; ceux
    /// qui manquent s'ajoutent à la fin ; compétences, langues, projets, engagements, centres d'intérêt et référents absents s'ajoutent. Rien
    /// n'est retiré (question 5 de la fiche).
    /// </summary>
    public static CvDocument Refresh(CvDocument global, CvDocument tailored)
    {
        ArgumentNullException.ThrowIfNull(global);
        ArgumentNullException.ThrowIfNull(tailored);

        var experiences = tailored.Experiences.Select(mine =>
            global.Experiences.FirstOrDefault(e => Same(e.Company, mine.Company) && Same(e.Start, mine.Start)) is { } fact
                ? mine with { Company = fact.Company, City = fact.City, Start = fact.Start, End = fact.End }
                : mine).ToList();
        experiences.AddRange(global.Experiences.Where(e => !tailored.Experiences.Any(mine => Same(mine.Company, e.Company) && Same(mine.Start, e.Start))));

        var educations = tailored.Educations.Select(mine =>
            global.Educations.FirstOrDefault(e => Same(e.School, mine.School) && Same(e.Year, mine.Year)) is { } fact
                ? mine with { School = fact.School, City = fact.City, Year = fact.Year }
                : mine).ToList();
        educations.AddRange(global.Educations.Where(e => !tailored.Educations.Any(mine => Same(mine.School, e.School) && Same(mine.Year, e.Year))));

        return tailored with
        {
            Identity = global.Identity with { Headline = tailored.Identity.Headline.Length > 0 ? tailored.Identity.Headline : global.Identity.Headline },
            Experiences = experiences.Take(CvDocumentRules.MaxEntries).ToList(),
            Educations = educations.Take(CvDocumentRules.MaxEntries).ToList(),
            Skills = Added(tailored.Skills, global.Skills, skill => skill, CvDocumentRules.MaxTags),
            Languages = Added(tailored.Languages, global.Languages, language => language.Name, CvDocumentRules.MaxEntries),
            Projects = Added(tailored.Projects, global.Projects, project => project.Name, CvDocumentRules.MaxEntries),
            Volunteering = Added(tailored.Volunteering, global.Volunteering, v => v.Role + v.Organization, CvDocumentRules.MaxEntries),
            Interests = Added(tailored.Interests, global.Interests, interest => interest, CvDocumentRules.MaxTags),
            Referees = Added(tailored.Referees, global.Referees, referee => referee.Name, CvDocumentRules.MaxReferees),
        };
    }

    /// <summary>Vrai si <see cref="Refresh"/> changerait le CV adapté.</summary>
    public static bool NeedsRefresh(CvDocument global, CvDocument tailored)
    {
        // Refresh garde les listes de missions du CV adapté : l'égalité des enregistrements suffit, poste par poste.
        var refreshed = Refresh(global, tailored);
        return refreshed.Identity != tailored.Identity
            || !refreshed.Experiences.SequenceEqual(tailored.Experiences)
            || !refreshed.Educations.SequenceEqual(tailored.Educations)
            || !refreshed.Skills.SequenceEqual(tailored.Skills)
            || !refreshed.Languages.SequenceEqual(tailored.Languages)
            || !refreshed.Projects.SequenceEqual(tailored.Projects)
            || !refreshed.Volunteering.SequenceEqual(tailored.Volunteering)
            || !refreshed.Interests.SequenceEqual(tailored.Interests)
            || !refreshed.Referees.SequenceEqual(tailored.Referees);
    }

    private static List<T> Added<T>(IReadOnlyList<T> mine, IReadOnlyList<T> global, Func<T, string> key, int max)
    {
        var known = mine.Select(item => Normalize(key(item))).ToHashSet(StringComparer.Ordinal);
        return mine.Concat(global.Where(item => known.Add(Normalize(key(item))))).Take(max).ToList();
    }

    /// <summary>Tout le texte d'un CV : un nombre réécrit (CV adapté, lettre) doit s'y trouver.</summary>
    public static string FactsOf(CvDocument cv) => FullText(cv);

    /// <summary>Tout le texte du CV global : un nombre réécrit doit s'y trouver.</summary>
    private static string FullText(CvDocument cv) => string.Join('\n', new[] { cv.Identity.Headline, cv.Summary }
        .Concat(cv.Experiences.SelectMany(e => e.Missions.Prepend($"{e.Title} {e.Company} {e.Start} {e.End}")))
        .Concat(cv.Educations.Select(e => $"{e.Degree} {e.School} {e.Year}"))
        .Concat(cv.Skills)
        .Concat(cv.Projects.Select(p => $"{p.Name} {p.Description}"))
        .Concat(cv.Volunteering.Select(v => $"{v.Role} {v.Organization} {v.Description}")));

    private static string Text(string original, string written, string facts, int max)
    {
        var text = written.Trim();
        return text.Length == 0 || text.Length > max || CvFacts.AddsNumbers(facts, text) ? original : text;
    }

    private static List<string> Lines(IReadOnlyList<string> lines) =>
        lines.Select(line => line.Trim()).Where(line => line.Length is > 0 and <= CvDocumentRules.LongText).ToList();

    private static bool Same(string a, string b) => Normalize(a) == Normalize(b);

    /// <summary>Casse, accents et espaces ignorés : « Société Générale » = « societe  generale ».</summary>
    public static string Normalize(string text)
    {
        var plain = new StringBuilder();
        foreach (var c in text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && !char.IsWhiteSpace(c))
            {
                plain.Append(c);
            }
        }

        return plain.ToString();
    }
}