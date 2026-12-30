using System.Globalization;
using System.Text;

using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>
/// Le prix, les langues et la mise à jour d'un CV adapté (UC-060, UC-067). Son écriture suit <see cref="TailoringRules"/> (UC-069).
/// </summary>
public static class TailoredCvRules
{
    public const int Credits = 3;
    public static readonly IReadOnlyList<string> Languages = ["fr", "en"];

    public static string Language(string language) =>
        Languages.Contains(language) ? language : throw new TailoredCvLanguageInvalid();

    /// <summary>
    /// UC-067 R2 : recopie dans le CV adapté les ajouts et changements du CV global, sans IA et sans réécrire le reste. L'identité vient du
    /// CV global (le titre du CV adapté reste) ; un poste ou un diplôme connu garde son texte adapté et prend les faits du CV global ; ceux
    /// qui manquent s'ajoutent à la fin ; compétences, langues, projets, engagements, centres d'intérêt et référents absents s'ajoutent. Rien
    /// n'est retiré (question 5 de la fiche). Avec <paramref name="original"/> (UC-069), seul ce qui est entré au CV global depuis
    /// l'adaptation s'ajoute : une compétence reformulée n'est pas une compétence manquante. UC-097 R6 : vers un CV écrit dans l'autre
    /// langue, seuls les faits qui ne se traduisent pas (nom, contacts, dates) sont recopiés.
    /// </summary>
    public static CvDocument Refresh(
        CvDocument global, CvDocument tailored, CvDocument? original = null, IReadOnlyList<string>? askedSites = null)
    {
        ArgumentNullException.ThrowIfNull(global);
        ArgumentNullException.ThrowIfNull(tailored);

        var isTranslated = AreInTwoLanguages(global, tailored);
        var experiences = tailored.Experiences.Select(mine =>
            global.Experiences.FirstOrDefault(e => Same(e.Company, mine.Company) && Same(e.Start, mine.Start)) is { } fact
                ? mine with { Company = fact.Company, City = isTranslated ? mine.City : fact.City, Start = fact.Start, End = fact.End }
                : mine).ToList();
        if (isTranslated)
        {
            var identity = global.Identity;
            return tailored with
            {
                Identity = tailored.Identity with
                {
                    FullName = identity.FullName,
                    Phone = identity.Phone,
                    Email = identity.Email,
                    BirthDate = identity.BirthDate,
                },
                Experiences = experiences,
                Links = AddedLinks(),
            };
        }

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
            Skills = Added(tailored.Skills, global.Skills, original?.Skills, skill => skill, CvDocumentRules.MaxTags),
            Languages = Added(tailored.Languages, global.Languages, original?.Languages, language => language.Name, CvDocumentRules.MaxEntries),
            Projects = Added(tailored.Projects, global.Projects, original?.Projects, project => project.Name, CvDocumentRules.MaxEntries),
            Volunteering = Added(tailored.Volunteering, global.Volunteering, original?.Volunteering, v => v.Role + v.Organization, CvDocumentRules.MaxEntries),
            Interests = Added(tailored.Interests, global.Interests, original?.Interests, interest => interest, CvDocumentRules.MaxTags),
            Referees = Added(tailored.Referees, global.Referees, original?.Referees, referee => referee.Name, CvDocumentRules.MaxReferees),
            Links = AddedLinks(),
        };

        // Une adresse ne se traduit pas. Un lien ajouté que l'offre demande est allumé (UC-108 R5) ; l'interrupteur d'un lien déjà là
        // reste celui que le candidat a laissé.
        List<CvLink> AddedLinks()
        {
            var links = Added(tailored.Links, global.Links, original?.Links, link => CvLinks.Key(link.Url), CvLinks.Max);
            for (var i = tailored.Links.Count; i < links.Count; i++)
            {
                if (askedSites?.Any(site => CvLinkSites.Answers(links[i].Url, site)) == true)
                {
                    links[i] = links[i] with { OnCv = true };
                }
            }

            return links;
        }
    }

    /// <summary>Vrai si <see cref="Refresh"/> changerait le CV adapté.</summary>
    public static bool NeedsRefresh(CvDocument global, CvDocument tailored, CvDocument? original = null)
    {
        // Refresh garde les listes de missions du CV adapté : l'égalité des enregistrements suffit, poste par poste.
        var refreshed = Refresh(global, tailored, original);
        return refreshed.Identity != tailored.Identity
            || !refreshed.Experiences.SequenceEqual(tailored.Experiences)
            || !refreshed.Educations.SequenceEqual(tailored.Educations)
            || !refreshed.Skills.SequenceEqual(tailored.Skills)
            || !refreshed.Languages.SequenceEqual(tailored.Languages)
            || !refreshed.Projects.SequenceEqual(tailored.Projects)
            || !refreshed.Volunteering.SequenceEqual(tailored.Volunteering)
            || !refreshed.Interests.SequenceEqual(tailored.Interests)
            || !refreshed.Referees.SequenceEqual(tailored.Referees)
            || !refreshed.Links.SequenceEqual(tailored.Links);
    }

    // Deux textes trop courts pour trancher passent pour la même langue.
    private static bool AreInTwoLanguages(CvDocument one, CvDocument other) =>
        (CvLanguages.Of(one, ""), CvLanguages.Of(other, "")) is ("fr", "en") or ("en", "fr");

    private static List<T> Added<T>(IReadOnlyList<T> mine, IReadOnlyList<T> global, IReadOnlyList<T>? original, Func<T, string> key, int max)
    {
        var known = mine.Concat(original ?? []).Select(item => Normalize(key(item))).ToHashSet(StringComparer.Ordinal);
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