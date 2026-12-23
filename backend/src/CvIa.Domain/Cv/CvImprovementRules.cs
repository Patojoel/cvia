using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>UC-047 R1, R2 : les sections que l'IA peut améliorer. Expériences, formations, identité, langues et référents en sont exclus.</summary>
public enum CvSection
{
    Headline,
    Summary,
    Skills,
    Projects,
    Volunteering,
    Interests,
}

/// <summary>
/// UC-047 : quelles sections s'améliorent, combien ça coûte, et ce que l'on garde d'une proposition de l'IA. Une proposition ne prend de
/// l'IA que le texte des sections demandées ; tout le reste vient du CV du candidat (R5 du PRD).
/// </summary>
public static class CvImprovementRules
{
    /// <summary>UC-064 R2 (EDIT-02) : une consigne sur un CV adapté coûte 1 crédit, quelle que soit la portée.</summary>
    public const int TailoredCredits = 1;

    public const int MaxInstruction = 200;

    /// <summary>Le nombre de propositions demandées en un appel : la deuxième est l'« autre proposition » offerte (R9).</summary>
    public const int Variants = 2;

    public static readonly IReadOnlyList<string> Tones = ["none", "shorter", "formal", "impactful"];

    private static readonly Dictionary<string, CvSection> Codes = new(StringComparer.Ordinal)
    {
        ["headline"] = CvSection.Headline,
        ["summary"] = CvSection.Summary,
        ["skills"] = CvSection.Skills,
        ["projects"] = CvSection.Projects,
        ["volunteering"] = CvSection.Volunteering,
        ["interests"] = CvSection.Interests,
    };

    public static string Code(CvSection section) => Codes.Single(pair => pair.Value == section).Key;

    /// <summary>Les sections demandées, sans doublon. Une section inconnue ou exclue (expériences, formations…) : refus.</summary>
    public static IReadOnlyList<CvSection> Parse(IReadOnlyCollection<string> codes)
    {
        if (codes.Count == 0)
        {
            throw new CvSectionNotImprovable();
        }

        return codes.Select(code => Codes.TryGetValue(code, out var section) ? section : throw new CvSectionNotImprovable())
            .Distinct()
            .Order()
            .ToList();
    }

    /// <summary>R7 : une section, 1 crédit ; plusieurs (« tout le CV »), 2 crédits.</summary>
    public static int Credits(IReadOnlyCollection<CvSection> sections) => sections.Count == 1 ? 1 : 2;

    /// <summary>R10 : chaque section demandée doit avoir du contenu.</summary>
    public static void CheckFilled(CvDocument document, IReadOnlyCollection<CvSection> sections)
    {
        if (sections.Any(section => !IsFilled(document, section)))
        {
            throw new CvSectionEmpty();
        }
    }

    public static bool IsFilled(CvDocument document, CvSection section) => section switch
    {
        CvSection.Headline => Filled(document.Identity.Headline),
        CvSection.Summary => Filled(document.Summary),
        CvSection.Skills => document.Skills.Any(Filled),
        CvSection.Projects => document.Projects.Any(p => Filled(p.Description)),
        CvSection.Volunteering => document.Volunteering.Any(v => Filled(v.Description)),
        CvSection.Interests => document.Interests.Any(Filled),
        _ => false,
    };

    /// <summary>
    /// Le CV d'origine où seules les sections demandées prennent le texte proposé. Un texte qui ajoute un nombre absent du CV, une liste
    /// plus longue que l'originale, ou des projets en nombre différent : la section reste comme avant (R3).
    /// </summary>
    public static CvDocument Keep(CvDocument original, CvDocument proposal, IReadOnlyCollection<CvSection> sections)
    {
        var source = Source(original);
        var kept = original;
        foreach (var section in sections)
        {
            kept = section switch
            {
                CvSection.Headline => kept with { Identity = kept.Identity with { Headline = Text(original.Identity.Headline, proposal.Identity.Headline, source, CvDocumentRules.ShortText) } },
                CvSection.Summary => kept with { Summary = Text(original.Summary, proposal.Summary, source, CvDocumentRules.LongText) },
                CvSection.Skills => kept with { Skills = Tags(original.Skills, proposal.Skills, source) },
                CvSection.Interests => kept with { Interests = Tags(original.Interests, proposal.Interests, source) },
                CvSection.Projects => kept with
                {
                    Projects = SameCount(original.Projects, proposal.Projects)
                        ? original.Projects.Select((p, i) => p with { Description = Description(p.Description, proposal.Projects[i].Description, source) }).ToList()
                        : original.Projects,
                },
                CvSection.Volunteering => kept with
                {
                    Volunteering = SameCount(original.Volunteering, proposal.Volunteering)
                        ? original.Volunteering.Select((v, i) => v with { Description = Description(v.Description, proposal.Volunteering[i].Description, source) }).ToList()
                        : original.Volunteering,
                },
                _ => kept,
            };
        }

        return CvDocumentRules.Validate(kept);
    }

    /// <summary>Vrai si au moins une section demandée a changé.</summary>
    public static bool Changes(CvDocument original, CvDocument kept, IReadOnlyCollection<CvSection> sections) =>
        sections.Any(section => section switch
        {
            CvSection.Headline => original.Identity.Headline != kept.Identity.Headline,
            CvSection.Summary => original.Summary != kept.Summary,
            CvSection.Skills => !original.Skills.SequenceEqual(kept.Skills),
            CvSection.Interests => !original.Interests.SequenceEqual(kept.Interests),
            CvSection.Projects => !original.Projects.SequenceEqual(kept.Projects),
            CvSection.Volunteering => !original.Volunteering.SequenceEqual(kept.Volunteering),
            _ => false,
        });

    private static string Source(CvDocument document) => string.Join(
        "\n",
        new[] { document.Identity.Headline, document.Summary }
            .Concat(document.Experiences.SelectMany(e => e.Missions.Append(e.Title).Append(e.Start).Append(e.End)))
            .Concat(document.Educations.Select(e => $"{e.Degree} {e.Year}"))
            .Concat(document.Skills)
            .Concat(document.Projects.Select(p => $"{p.Name} {p.Description}"))
            .Concat(document.Volunteering.Select(v => v.Description))
            .Concat(document.Interests));

    private static string Text(string original, string proposed, string source, int max)
    {
        var text = (proposed ?? "").Trim();
        return Filled(original) && text.Length > 0 && text.Length <= max && !CvFacts.AddsNumbers(source, text) ? text : original;
    }

    private static string Description(string original, string proposed, string source) =>
        Filled(original) ? Text(original, proposed, source, CvDocumentRules.LongText) : original;

    private static IReadOnlyList<string> Tags(IReadOnlyList<string> original, IReadOnlyList<string> proposed, string source)
    {
        var tags = (proposed ?? []).Select(tag => (tag ?? "").Trim()).Where(tag => tag.Length > 0).ToList();
        var usable = tags.Count > 0
            && tags.Count <= original.Count(Filled)
            && tags.All(tag => tag.Length <= CvDocumentRules.ShortText)
            && !CvFacts.AddsNumbers(source, string.Join("\n", tags));
        return usable ? tags : original;
    }

    private static bool SameCount<T>(IReadOnlyList<T> original, IReadOnlyList<T>? proposed) => proposed is not null && proposed.Count == original.Count;

    private static bool Filled(string value) => !string.IsNullOrWhiteSpace(value);
}