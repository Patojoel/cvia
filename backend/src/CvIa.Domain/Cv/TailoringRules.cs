using System.Text.RegularExpressions;

using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-069 : assemble le CV adapté à partir de ce que l'assistant a écrit. Chaque ligne écrite cite sa source dans le CV (R3) ; ce qui ajoute
/// un fait garde le texte d'origine de cette ligne (R4) ; ce qui n'est pas repris reste (R6). Identité, postes, entreprises, dates, écoles
/// viennent toujours du CV global.
/// </summary>
public static partial class TailoringRules
{
    /// <summary>R7 : compétences tirées des missions, au plus.</summary>
    public const int MaxDeducedSkills = 5;

    /// <summary>Une compétence est un nom court : au-delà, c'est une phrase, et le texte d'origine reste.</summary>
    public const int MaxSkillWords = 5;

    /// <summary>L'index du résumé dans <see cref="Claims"/>.</summary>
    public const int SummaryClaim = -1;

    /// <summary>L'index du titre visé dans <see cref="Claims"/> : sa source est l'intitulé de l'offre et les postes du CV.</summary>
    public const int HeadlineClaim = -2;

    public static TailoringResult Assemble(CvDocument global, WrittenCv written, TailoringContext context)
    {
        ArgumentNullException.ThrowIfNull(global);
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(context);
        return new Assembly(global, written, context).Build();
    }

    /// <summary>R5 : les lignes à relire. Une ligne recopiée telle quelle n'a rien à relire.</summary>
    public static IReadOnlyList<WrittenClaim> Claims(CvDocument global, WrittenCv written, string offerTitle)
    {
        ArgumentNullException.ThrowIfNull(global);
        ArgumentNullException.ThrowIfNull(written);
        var known = CvLines.Of(global).ToDictionary(line => line.Id, line => line.Text, StringComparer.Ordinal);
        var claims = written.Lines
            .Select((line, index) => new WrittenClaim(index, string.Join('\n', line.From.Where(known.ContainsKey).Select(id => known[id])), line.Text.Trim()))
            .Where(claim => claim.Source.Length > 0 && claim.Text.Length > 0 && claim.Text != claim.Source.Trim());
        if (written.Profile is not { } profile)
        {
            return claims.ToList();
        }

        var position = PositionOf(offerTitle);
        var titles = string.Join('\n', global.Experiences.Select(job => job.Title).Prepend(global.Identity.Headline).Prepend(position));
        WrittenClaim[] top =
        [
            new(HeadlineClaim, titles, profile.Headline.Trim()),
            new(SummaryClaim, TailoredCvRules.FactsOf(global), profile.Summary.Trim()),
        ];
        return [.. top.Where(claim => claim.Text.Length > 0 && !string.Equals(claim.Text, position, StringComparison.OrdinalIgnoreCase)), .. claims];
    }

    /// <summary>R5 : applique la relecture. Une ligne sans version fidèle disparaît : son texte d'origine revient à l'assemblage.</summary>
    public static WrittenCv Correct(WrittenCv written, IReadOnlyList<WrittenCorrection> corrections)
    {
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(corrections);
        var texts = corrections.GroupBy(c => c.Index).ToDictionary(group => group.Key, group => group.Last().Text.Trim());
        var profile = written.Profile is { } old
            ? new WrittenProfile(texts.GetValueOrDefault(HeadlineClaim, old.Headline), texts.GetValueOrDefault(SummaryClaim, old.Summary))
            : null;
        return new WrittenCv(profile, written.Lines.Select((line, i) => texts.TryGetValue(i, out var text) ? line with { Text = text } : line).ToList());
    }

    /// <summary>R8 : le titre ou le résumé, et une mission ou les compétences, doivent avoir changé ; un résumé est toujours écrit (R2).</summary>
    public static void EnsureAdapted(TailoringResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var sections = result.Changes.Select(change => change.Section).ToHashSet(StringComparer.Ordinal);
        var profile = sections.Contains(TailoringSections.Headline) || sections.Contains(TailoringSections.Summary);
        var hasBody = result.Document.Skills.Count > 0 || result.Document.Experiences.Any(job => job.Missions.Count > 0);
        var body = sections.Contains(TailoringSections.Mission) || sections.Contains(TailoringSections.Skills);
        if (!profile || (hasBody && !body) || result.Document.Summary.Length == 0)
        {
            throw new TailoringUnchanged();
        }
    }

    /// <summary>Un chiffre (« environ 300 par mois ») ou une aide (« helped to update ») a disparu d'une mission.</summary>
    public static bool LosesFacts(CvDocument cv, IReadOnlyList<WrittenLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var known = CvLines.Of(cv).ToDictionary(line => line.Id, line => line.Text, StringComparer.Ordinal);
        return lines.Where(line => line.Kind == CvLineKinds.Mission).Any(line =>
        {
            var source = string.Join(' ', line.From.Where(known.ContainsKey).Select(id => known[id]));
            return CvFacts.AddsNumbers(line.Text, source) || TailoringGuard.ClaimsAloneWhatWasHelped(source, line.Text);
        });
    }

    /// <summary>« Assistant comptable (H/F) » donne « Assistant comptable ».</summary>
    public static string PositionOf(string offerTitle)
    {
        var title = Spaces().Replace(GenderMention().Replace(offerTitle ?? "", " "), " ").Trim(' ', '-', ',', ':', '/');
        return title.Length > CvDocumentRules.ShortText ? "" : title;
    }

    [GeneratedRegex(@"\(?\b(h\s*/\s*f|f\s*/\s*h|m\s*/\s*f|m\s*/\s*w)\b\)?", RegexOptions.IgnoreCase)]
    private static partial Regex GenderMention();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();

    private sealed class Assembly(CvDocument global, WrittenCv written, TailoringContext context)
    {
        private readonly Dictionary<string, string> _known = CvLines.Of(global).ToDictionary(line => line.Id, line => line.Text, StringComparer.Ordinal);
        private readonly HashSet<string> _cited = new(StringComparer.Ordinal);
        private readonly List<TailoringChange> _changes = [];
        private readonly string _facts = TailoredCvRules.FactsOf(global);
        private readonly TailoringGuard _guard = new(
            string.Join('\n', TailoredCvRules.FactsOf(global), string.Join('\n', global.Languages.Select(l => $"{l.Name} {l.Level}")), string.Join('\n', global.Interests)),
            context.Absent,
            context.OfferTitle,
            context.IsTranslated);

        public TailoringResult Build()
        {
            var (headline, summary) = Profile();
            var document = global with
            {
                Identity = global.Identity with { Headline = headline },
                Summary = summary,
                Experiences = global.Experiences.Select(Job).ToList(),
                Skills = Skills(),
                // UC-108 R5 : les liens viennent du CV global, jamais de l'assistant ; ceux que l'offre demande sont allumés.
                Links = global.Links
                    .Select(link => context.AskedLinks.Any(asked => CvLinkSites.Answers(link.Url, asked)) ? link with { OnCv = true } : link)
                    .ToList(),
                Educations = Entries(global.Educations, CvLineKinds.Degree, CvLines.Degree, (e, text) => e with { Degree = text }, e => e.Degree, CvDocumentRules.ShortText, TailoringSections.Educations),
                Projects = Entries(global.Projects, CvLineKinds.Project, CvLines.Project, (p, text) => p with { Description = text }, p => p.Description, CvDocumentRules.LongText, TailoringSections.Projects),
                Volunteering = Volunteering(),
                Languages = Languages(),
                Interests = Entries(global.Interests, CvLineKinds.Interest, CvLines.Interest, (_, text) => text, i => i, CvDocumentRules.ShortText, TailoringSections.Interests),
            };
            return new TailoringResult(document, _changes);
        }

        private (string Headline, string Summary) Profile()
        {
            if (written.Profile is not { } profile)
            {
                return (global.Identity.Headline, global.Summary);
            }

            // Le titre visé est celui de l'offre : ce n'est pas un fait du parcours, mais il n'ajoute ni nombre, ni adresse, ni nom.
            var position = PositionOf(context.OfferTitle);
            var headline = Clean(profile.Headline);
            if (!_guard.AllowsHeadline(position, headline))
            {
                headline = position.Length > 0 && !TailoringGuard.HasAddress(position) ? position : global.Identity.Headline;
            }

            // R4 : seule la phrase fautive part, pas tout le résumé.
            var sentences = SentenceEnd().Split(profile.Summary.Trim()).Select(s => s.Trim()).Where(s => _guard.AllowsSentence(_facts, s, CvDocumentRules.LongText));
            var summary = string.Join(' ', sentences);
            if (summary.Length is 0 or > CvDocumentRules.LongText)
            {
                summary = global.Summary;
            }

            Changed(TailoringSections.Headline, 0, [global.Identity.Headline], [headline]);
            Changed(TailoringSections.Summary, 0, [global.Summary], [summary]);
            return (headline, summary);
        }

        private CvExperience Job(CvExperience job, int index)
        {
            var title = Text(CvLineKinds.JobTitle, CvLines.JobTitle(index), job.Title, CvDocumentRules.ShortText);
            Changed(TailoringSections.JobTitle, index, [job.Title], [title]);

            var own = Enumerable.Range(0, job.Missions.Count).Select(j => CvLines.Mission(index, j)).Where(_known.ContainsKey).ToList();
            var missions = new List<string>();
            foreach (var line in Lines(CvLineKinds.Mission).Where(line => line.From.All(own.Contains)))
            {
                var sources = line.From.Where(_cited.Add).ToList();
                if (sources.Count == 0)
                {
                    continue;
                }

                var before = sources.Select(id => _known[id]).ToList();
                if (_guard.AllowsSentence($"{string.Join('\n', before)}\n{job.Start} {job.End}", line.Text, CvDocumentRules.LongText)
                    && !TailoringGuard.ClaimsAloneWhatWasHelped(string.Join('\n', before), line.Text))
                {
                    missions.Add(line.Text);
                    MissionChanged(index, before, line.Text, line.Demand);
                }
                else
                {
                    missions.AddRange(before);
                }
            }

            foreach (var id in own.Where(_cited.Add))
            {
                missions.Add(_known[id]);
                MissionChanged(index, [_known[id]], _known[id], demand: null);
            }

            return job with { Title = title, Missions = missions };
        }

        private void MissionChanged(int job, List<string> before, string after, int? demand)
        {
            var answer = before.Select(text => context.Confirmed.FirstOrDefault(c => c.Text == text)?.Level).ToList();
            if (answer.TrueForAll(level => level is not null))
            {
                _changes.Add(new TailoringChange(TailoringSections.Mission, job, [], [after], DemandOf(demand), answer[0]));
                return;
            }

            Changed(TailoringSections.Mission, job, before, [after], DemandOf(demand));
        }

        private IReadOnlyList<string> Skills()
        {
            var skills = new List<string>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var deduced = 0;
            foreach (var line in Lines(CvLineKinds.Skill))
            {
                var own = line.From.Where(id => id[0] == 'S').ToList();
                var fresh = own.Where(_cited.Add).ToList();
                if (own.Count > 0 ? fresh.Count == 0 : ++deduced > MaxDeducedSkills)
                {
                    continue;
                }

                var source = string.Join('\n', line.From.Select(id => _known[id]));
                IEnumerable<string> kept = line.Text.Split(' ').Length <= MaxSkillWords && _guard.Allows(source, line.Text, CvDocumentRules.ShortText) ? [line.Text] : fresh.Select(id => _known[id]);
                skills.AddRange(kept.Where(text => names.Add(TailoredCvRules.Normalize(text))));
            }

            if (skills.Count == 0)
            {
                return global.Skills;
            }

            skills.AddRange(global.Skills.Where((text, i) => _cited.Add(CvLines.Skill(i)) && names.Add(TailoredCvRules.Normalize(text))));
            var result = skills.Take(CvDocumentRules.MaxTags).ToList();
            Changed(TailoringSections.Skills, 0, global.Skills, result);
            return result;
        }

        private List<CvVolunteering> Volunteering()
        {
            var roles = global.Volunteering
                .Select((v, i) => v with { Role = Text(CvLineKinds.Role, CvLines.Role(i), v.Role, CvDocumentRules.ShortText) })
                .ToList();
            return Entries(
                roles, CvLineKinds.Volunteering, CvLines.Volunteering, (v, text) => v with { Description = text }, v => v.Description,
                CvDocumentRules.LongText, TailoringSections.Volunteering, global.Volunteering.Select(Shown).ToList(), Shown);

            static string Shown(CvVolunteering v) => v.Description.Length > 0 ? $"{v.Role} : {v.Description}" : v.Role;
        }

        private List<CvLanguage> Languages()
        {
            var languages = global.Languages.Select((l, i) => new CvLanguage(
                Text(CvLineKinds.Language, CvLines.Language(i), l.Name, CvDocumentRules.ShortText),
                Text(CvLineKinds.Level, CvLines.Level(i), l.Level, CvDocumentRules.ShortText))).ToList();
            Changed(TailoringSections.Languages, 0, global.Languages.Select(Shown).ToList(), languages.Select(Shown).ToList());
            return languages;

            static string Shown(CvLanguage l) => l.Level.Length > 0 ? $"{l.Name} ({l.Level})" : l.Name;
        }

        /// <summary>Des éléments réécrits, les plus utiles à l'offre d'abord (l'ordre de l'assistant), les autres ensuite.</summary>
        private List<T> Entries<T>(
            IReadOnlyList<T> items, string kind, Func<int, string> idOf, Func<T, string, T> with, Func<T, string> textOf, int max, string section,
            IReadOnlyList<string>? before = null, Func<T, string>? shown = null)
        {
            var order = Lines(kind).Select(line => line.From[0]).Distinct(StringComparer.Ordinal).ToList();
            var result = items
                .Select((item, i) => (Item: textOf(item).Length == 0 ? item : with(item, Text(kind, idOf(i), textOf(item), max)), Rank: order.IndexOf(idOf(i)), Index: i))
                .OrderBy(e => e.Rank < 0 ? int.MaxValue : e.Rank).ThenBy(e => e.Index)
                .Select(e => e.Item)
                .ToList();
            var show = shown ?? textOf;
            Changed(section, 0, before ?? items.Select(show).ToList(), result.Select(show).ToList());
            return result;
        }

        /// <summary>Le texte écrit pour une seule ligne du CV, ou l'original.</summary>
        private string Text(string kind, string id, string original, int max) =>
            Lines(kind).FirstOrDefault(line => line.From.Count == 1 && line.From[0] == id) is { } line && _guard.Allows(original, line.Text, max)
                ? line.Text
                : original;

        private IEnumerable<WrittenLine> Lines(string kind) => written.Lines
            .Where(line => line.Kind == kind)
            .Select(line => line with { Text = Clean(line.Text), From = line.From.Distinct(StringComparer.Ordinal).ToList() })
            .Where(line => line.From.Count > 0 && line.From.All(_known.ContainsKey));

        private string? DemandOf(int? index) => index is { } i && i >= 0 && i < context.Demands.Count ? context.Demands[i] : null;

        private void Changed(string section, int entry, IReadOnlyList<string> before, IReadOnlyList<string> after, string? demand = null)
        {
            if (!before.SequenceEqual(after, StringComparer.Ordinal))
            {
                _changes.Add(new TailoringChange(section, entry, before.Where(text => text.Length > 0).ToList(), after, demand));
            }
        }

        private static string Clean(string text) => Spaces().Replace(text ?? "", " ").Trim().TrimStart('-', '•', '*', ' ');
    }
}