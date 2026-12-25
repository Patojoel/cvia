using System.Globalization;
using System.Text.RegularExpressions;

using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// L'assistant de Development et Test : déterministe, sans réseau, et qui n'ajoute jamais rien (R5). Il découpe, met des majuscules
/// et des points ; il range un texte importé ligne par ligne. Jamais branché en production (<c>Ai:EnableScriptedAssistant</c>).
/// </summary>
internal sealed partial class ScriptedCvAssistant : ICvAssistant
{
    public Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken)
    {
        var sentences = Sentences(text);
        IReadOnlyList<string> lines = kind == RewriteKind.Summary ? [string.Join(" ", sentences)] : sentences;
        return Task.FromResult(lines);
    }

    public Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) =>
        Task.FromResult(language == "en"
            ? "I hold a bachelor's degree in accounting from the University of Douala, 2021."
            : "J'ai une licence en comptabilité de l'Université de Douala, obtenue en 2021.");

    public Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken)
    {
        var lines = (source.Text ?? "")
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(line => Clip(line, CvDocumentRules.ShortText))
            .ToList();
        var email = lines.FirstOrDefault(line => line.Contains('@', StringComparison.Ordinal)) ?? "";
        var phone = lines.FirstOrDefault(line => line.Count(char.IsDigit) >= 9 && !line.Contains('@', StringComparison.Ordinal)) ?? "";
        var rest = lines.Skip(2).Where(line => line != email && line != phone);
        var document = CvDocument.Empty with
        {
            Identity = new CvIdentity(lines.ElementAtOrDefault(0) ?? "", lines.ElementAtOrDefault(1) ?? "", "", phone, email),
            Summary = Clip(string.Join(" ", rest), CvDocumentRules.LongText),
        };
        return Task.FromResult(document);
    }

    public Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken)
    {
        var document = answers with
        {
            Summary = string.Join(" ", Sentences(answers.Summary)),
            Experiences = answers.Experiences
                .Select(e => e with { Missions = e.Missions.SelectMany(Sentences).Take(CvDocumentRules.MaxMissions).ToList() })
                .ToList(),
        };
        return Task.FromResult(document);
    }

    /// <summary>UC-093 : des propositions qui nomment le métier, pour les reconnaître à l'écran ; « azerty » n'en est pas un.</summary>
    public Task<JobChoices> SuggestForJob(JobChoicesSubject subject, CancellationToken cancellationToken)
    {
        var job = subject.Title;
        return Task.FromResult(subject.Key.Contains("azerty", StringComparison.Ordinal)
            ? JobChoices.None
            : subject.Language == "en"
                ? new JobChoices(
                    [$"Prepare the work ({job})", "Follow up requests", "Check the quality of the work", "Work with the team", "Report to the manager"],
                    [$"Practice ({Clip(job, 26)})", "Organisation", "Accuracy", "Teamwork", "Punctuality", "Autonomy"],
                    [$"Training ({job})", "Bachelor's degree", "Short course"])
                : new JobChoices(
                    [$"Préparer le travail ({job})", "Suivre les demandes", "Contrôler la qualité du travail", "Travailler avec l'équipe", "Rendre compte au responsable"],
                    [$"Pratique ({Clip(job, 26)})", "Organisation", "Rigueur", "Travail en équipe", "Ponctualité", "Autonomie"],
                    [$"Formation ({job})", "Licence", "Formation courte"]));
    }

    /// <summary>
    /// UC-047 : deux variantes sans rien ajouter. La première met en forme (phrases, majuscules, compétences triées), la seconde inverse
    /// l'ordre des phrases et des éléments.
    /// </summary>
    public Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken)
    {
        CvDocument Variant(bool reversed)
        {
            IEnumerable<string> Order(IEnumerable<string> items) => reversed ? items.Reverse() : items.Order(StringComparer.Ordinal);
            string Text(string text) => string.Join(" ", reversed ? Enumerable.Reverse(Sentences(text)) : Sentences(text));
            return cv with
            {
                Identity = cv.Identity with { Headline = Capitalize(cv.Identity.Headline.Trim()) },
                Summary = Text(cv.Summary),
                Skills = Order(cv.Skills.Where(s => s.Trim().Length > 0).Select(s => Capitalize(s.Trim()))).ToList(),
                Projects = cv.Projects.Select(p => p with { Description = Text(p.Description) }).ToList(),
                Volunteering = cv.Volunteering.Select(v => v with { Description = Text(v.Description) }).ToList(),
                Interests = Order(cv.Interests.Where(i => i.Trim().Length > 0).Select(i => Capitalize(i.Trim()))).ToList(),
            };
        }

        IReadOnlyList<CvDocument> variants = [Variant(reversed: false), Variant(reversed: true)];
        return Task.FromResult(variants);
    }

    /// <summary>
    /// UC-062 : une lettre écrite à partir du dernier poste, des compétences demandées par l'offre et du ton ; aucun nombre, aucun fait
    /// ajouté (ni les années du CV : la lettre n'en a pas besoin).
    /// </summary>
    public Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken)
    {
        var english = request.Language == "en";
        var job = cv.Experiences.Count > 0 ? cv.Experiences[0] : null;
        var skills = cv.Skills.Where(skill => request.Skills.Any(wanted => wanted.Trim().Equals(skill.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Take(3).ToList();
        var position = request.Title.Trim().Length > 0 ? request.Title.Trim() : english ? "this position" : "ce poste";
        var company = request.Company.Trim().Length > 0 ? request.Company.Trim() : english ? "your company" : "votre entreprise";
        var opening = english
            ? "Dear Sir or Madam,"
            : request.Tone == "modern" ? "Bonjour," : "Madame, Monsieur,";
        var why = english
            ? $"I am applying for the {position} position at {company}. Your offer matches what I do every day and what I want to grow in."
            : $"Je vous propose ma candidature au poste de {position} chez {company}. Votre offre correspond à ce que je fais chaque jour et à ce que je souhaite développer.";
        var proof = job is null
            ? english ? "My training has prepared me for these tasks." : "Ma formation m'a préparé à ces missions."
            : english
                ? $"As {job.Title} at {job.Company}, I have handled tasks close to the ones you describe."
                : $"En tant que {job.Title} chez {job.Company}, j'ai assuré des missions proches de celles que vous décrivez.";
        if (skills.Count > 0)
        {
            proof += english
                ? $" I use {string.Join(", ", skills)} regularly."
                : $" J'utilise régulièrement {string.Join(", ", skills)}.";
        }

        var closing = english
            ? "I would be glad to present my background during an interview.\n\nYours faithfully,"
            : request.Tone == "administrative"
                ? "Dans l'attente d'une suite favorable, je me tiens à votre disposition pour un entretien.\n\nVeuillez agréer, Madame, Monsieur, l'expression de ma haute considération."
                : "Je serais heureux de vous présenter mon parcours lors d'un entretien.\n\nVeuillez agréer, Madame, Monsieur, mes salutations distinguées.";
        return Task.FromResult($"{opening}\n\n{why}\n\n{proof}\n\n{closing}");
    }

    /// <summary>UC-068 : une demande par compétence de l'offre, trouvée si une ligne du CV la cite, sinon une question toute faite.</summary>
    public Task<IReadOnlyList<OfferDemandProposal>> Compare(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var english = request.Language == "en";
        var lines = CvLines.Of(cv);
        IReadOnlyList<OfferDemandProposal> demands = request.Skills.Select(skill => new OfferDemandProposal(
            Capitalize(skill.Trim()),
            lines.Where(line => line.Text.Contains(skill.Trim(), StringComparison.OrdinalIgnoreCase)).Select(line => line.Id).Take(1).ToList(),
            english ? $"Have you already worked with this: {skill.Trim()}?" : $"Avez-vous déjà travaillé sur ce point : {skill.Trim()} ?",
            english ? $"Work on: {skill.Trim()}" : $"Travail sur : {skill.Trim()}",
            english ? $"Help with: {skill.Trim()}" : $"Aide sur : {skill.Trim()}")).ToList();
        return Task.FromResult(demands);
    }

    /// <summary>UC-069, déterministe : le titre de l'offre, et un résumé fait du résumé du CV ou des intitulés occupés.</summary>
    public Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var jobs = string.Join(", ", cv.Experiences.Select(e => e.Title.Trim()).Where(title => title.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase));
        var career = jobs.Length == 0 ? "" : request.Language == "en" ? $"Experience as: {jobs}." : $"Expérience : {jobs}.";
        var summary = Clip(string.Join(" ", Sentences(cv.Summary).Prepend(career).Where(part => part.Length > 0)), CvDocumentRules.LongText);
        return Task.FromResult(new WrittenProfile(request.Title.Trim(), summary));
    }

    /// <summary>UC-069, déterministe : des phrases propres pour les missions, les compétences demandées par l'offre devant.</summary>
    public Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken)
    {
        int? DemandOf(string text)
        {
            var index = request.Demands.ToList().FindIndex(demand => text.Contains(demand.Trim(), StringComparison.OrdinalIgnoreCase));
            return index < 0 ? null : index;
        }

        IReadOnlyList<WrittenLine> lines = step == TailoringSteps.Experiences
            ? cv.Experiences.SelectMany((job, i) => job.Missions.Select((mission, j) => new WrittenLine(
                CvLineKinds.Mission, Reshaped(mission), [CvLines.Mission(i, j)], DemandOf(mission)))).ToList()
            : cv.Skills.Select((skill, i) => new WrittenLine(CvLineKinds.Skill, Capitalize(skill.Trim()), [CvLines.Skill(i)], DemandOf(skill)))
                .OrderBy(line => line.Demand is null ? 1 : 0)
                .ToList();
        return Task.FromResult(lines);
    }

    // Une forme différente sans toucher au sens : le point final est ajouté, ou retiré s'il y est déjà.
    private static string Reshaped(string text)
    {
        var line = Capitalize(text.Trim());
        return line.EndsWith('.') ? line.TrimEnd('.') : line + ".";
    }

    /// <summary>UC-069 R5 : rien n'est ajouté par cet assistant, donc rien à corriger.</summary>
    public Task<IReadOnlyList<WrittenCorrection>> CheckLines(IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WrittenCorrection>>([]);

    private static List<string> Sentences(string text) =>
        SentenceBreak().Split(text ?? "")
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .Select(part => Clip(Capitalize(part), CvDocumentRules.LongText - 1).TrimEnd('.') + ".")
            .ToList();

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];

    private static string Clip(string text, int max) => text.Length <= max ? text : text[..max];

    [GeneratedRegex(@"[.;\n]+|\s+et\s+|\s+and\s+")]
    private static partial Regex SentenceBreak();
}