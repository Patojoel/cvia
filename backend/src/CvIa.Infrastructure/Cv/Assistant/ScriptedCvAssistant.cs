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

    /// <summary>UC-102, déterministe : le rôle, puis les notes du candidat remises en phrases.</summary>
    public Task<string> DescribeProject(ProjectNotes notes, string language, CancellationToken cancellationToken)
    {
        var role = notes.Role.Trim();
        var sentences = notes.Notes.Split(['.', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Capitalize);
        var opening = role.Length == 0 ? "" : language == "en" ? $"My role: {role}. " : $"Mon rôle : {role}. ";
        return Task.FromResult($"{opening}{string.Join(". ", sentences)}.");
    }

    /// <summary>UC-098, déterministe : le poste visé et le dernier poste occupé.</summary>
    public Task<WrittenOfferMessage> Message(CvDocument cv, CoverLetterRequest request, bool isEmail, CancellationToken cancellationToken)
    {
        var english = request.Language == "en";
        var job = cv.Experiences.Count > 0 ? $"{cv.Experiences[^1].Title}, {cv.Experiences[^1].Company}" : cv.Identity.Headline;
        var who = cv.Identity.FullName;
        if (!isEmail)
        {
            return Task.FromResult(new WrittenOfferMessage("", english
                ? $"Hello, I am {who}. I am applying for this position: {request.Title}. My experience: {job}. When could we meet?"
                : $"Bonjour, je suis {who}. Je postule à ce poste : {request.Title}. Mon expérience : {job}. Quand pouvons-nous nous rencontrer ?"));
        }

        return Task.FromResult(english
            ? new WrittenOfferMessage(
                $"{request.Title}, {who}",
                $"Dear Sir or Madam,\n\nI am applying for this position: {request.Title}. My experience: {job}. I already handle tasks close to yours every day.\n\nMy CV is attached. I am available for an interview.")
            : new WrittenOfferMessage(
                $"{request.Title}, {who}",
                $"Madame, Monsieur,\n\nJe postule à ce poste : {request.Title}. Mon expérience : {job}. J'assure déjà chaque jour des tâches proches des vôtres.\n\nMon CV est joint. Je suis disponible pour un entretien."));
    }

    /// <summary>UC-094 : une demande essentielle par compétence de l'offre (sinon par mission, sinon son titre), les années et le diplôme lus dans la fiche.</summary>
    public Task<OfferGrid> ReadGrid(CvTailorRequest request, CancellationToken cancellationToken)
    {
        var asked = request.Skills.Count > 0 ? request.Skills : request.Missions.Count > 0 ? request.Missions : [request.Title];
        var demands = asked.Select(text => text.Trim()).Where(text => text.Length > 0)
            .Select(text => new GridDemand(Capitalize(FewWords(text)), text, OfferDemandKinds.Skill, IsEssential: true)).ToList();
        var years = Digits().Match(request.Experience) is { Success: true } digits ? int.Parse(digits.Value, CultureInfo.InvariantCulture) : 0;
        return Task.FromResult(new OfferGrid(demands, years, LevelOf(request.Education), ""));
    }

    /// <summary>
    /// UC-094 et UC-068 : une demande est couverte si une ligne du CV la cite, sinon une question toute faite. Un poste est du même métier s'il a un mot
    /// long en commun avec le titre de l'offre.
    /// </summary>
    public Task<OfferJudgement> Judge(
        CvDocument cv, OfferGrid grid, CvTailorRequest request, bool withQuestions, CancellationToken cancellationToken)
    {
        var english = request.Language == "en";
        var lines = CvLines.Of(cv);
        var verdicts = grid.Demands.Select((demand, i) =>
        {
            var text = demand.Wording;
            var evidence = lines.Where(line => line.Text.Contains(text, StringComparison.OrdinalIgnoreCase)).Select(line => line.Id).Take(1).ToList();
            var isAsked = evidence.Count == 0 && withQuestions;
            return new DemandVerdict(
                i, evidence.Count > 0 ? DemandVerdict.Covered : "absent", evidence,
                !isAsked ? "" : english ? $"Have you already worked with this: {text}?" : $"Avez-vous déjà travaillé sur ce point : {text} ?",
                !isAsked ? "" : english ? $"Work on: {text}" : $"Travail sur : {text}",
                !isAsked ? "" : english ? $"Help with: {text}" : $"Aide sur : {text}");
        }).ToList();
        var words = LongWord().Matches(request.Title).Select(match => match.Value).ToList();
        var related = cv.Experiences.Select((job, i) => (job, i))
            .Where(item => words.Exists(word => item.job.Title.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .Select(item => CvLines.JobTitle(item.i)).ToList();
        var degree = cv.Educations.Select((education, i) => (Level: LevelOf(education.Degree), i)).OrderByDescending(item => item.Level).FirstOrDefault((Level: -1, i: -1));
        return Task.FromResult(new OfferJudgement(verdicts, related, degree.i < 0 ? "" : CvLines.Degree(degree.i), degree.Level, degree.i >= 0));
    }

    /// <summary>UC-095, déterministe : « azerty » ne veut rien dire, une mission d'un seul mot est vague, une mission de cinq mots ou plus est précise.</summary>
    public Task<CvReview> Review(CvDocument cv, CancellationToken cancellationToken)
    {
        static bool IsNonsense(string text) => text.Contains("azerty", StringComparison.OrdinalIgnoreCase);
        static int Words(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var done = CvLines.Of(cv).Where(line => line.Id[0] is 'M' or 'P' or 'V').ToList();
        return Task.FromResult(new CvReview(
            IsNonsense(cv.Identity.Headline) ? "meaningless" : "clear",
            cv.Summary.Length == 0 ? "missing" : IsNonsense(cv.Summary) ? "meaningless" : Words(cv.Summary) < 6 ? "generic" : "specific",
            done.Where(line => IsNonsense(line.Text) || Words(line.Text) < 2)
                .Select(line => new WeakLine(line.Id, IsNonsense(line.Text) ? "meaningless" : "vague")).ToList(),
            done.Where(line => !IsNonsense(line.Text) && Words(line.Text) >= 5).Select(line => line.Id).ToList(),
            cv.Skills.Count == 0 ? "missing" : cv.Skills.Any(IsNonsense) ? "unrelated" : "coherent",
            "clean"));
    }

    /// <summary>UC-096, déterministe : le même métier est très proche, une compétence du CV nommée par l'offre est proche, le reste est éloigné.</summary>
    public Task<IReadOnlyList<OfferFitVerdict>> RankOffers(
        CvDocument cv, IReadOnlyList<OfferBrief> offers, string language, string countryCode, CancellationToken cancellationToken)
    {
        IReadOnlyList<OfferFitVerdict> verdicts = offers.Select((offer, index) =>
        {
            var job = cv.Experiences.Select((e, i) => (e.Title, Id: CvLines.JobTitle(i))).FirstOrDefault(e => CvWords.Says(offer.Title, e.Title));
            var skill = cv.Skills.Select((s, i) => (Name: s, Id: CvLines.Skill(i))).FirstOrDefault(s => offer.Text.Contains(s.Name, StringComparison.OrdinalIgnoreCase));
            return (job.Id, skill.Id) switch
            {
                ({ } id, _) => new OfferFitVerdict(index, OfferFitLevels.VeryClose, language == "en" ? $"Same job as {job.Title}" : $"Le même métier que {job.Title}", [id]),
                (_, { } id) => new OfferFitVerdict(index, OfferFitLevels.Close, language == "en" ? $"Asks for {skill.Name}" : $"Demande {skill.Name}", [id]),
                _ => new OfferFitVerdict(index, OfferFitLevels.Far, language == "en" ? "Another job" : "Un autre métier", []),
            };
        }).ToList();
        return Task.FromResult(verdicts);
    }

    // Le niveau d'un diplôme en années après le bac, -1 sans diplôme reconnu.
    private static int LevelOf(string text) =>
        new (string Word, int Level)[] { ("doctorat", 8), ("master", 5), ("licence", 3), ("bachelor", 3), ("bts", 2), ("bac", 0) }
            .Where(item => text.Contains(item.Word, StringComparison.OrdinalIgnoreCase)).Select(item => item.Level).DefaultIfEmpty(OfferGridRules.NoDiploma).First();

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

    // Un libellé tient en six mots (OfferGridRules).
    private static string FewWords(string text) => string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6));

    // Une forme différente sans toucher au sens : le point final est ajouté, ou retiré s'il y est déjà.
    private static string Reshaped(string text)
    {
        var line = Capitalize(text.Trim());
        return line.EndsWith('.') ? line.TrimEnd('.') : line + ".";
    }

    /// <summary>UC-097, déterministe : les mots courants d'un CV remplacés un par un ; le reste revient tel quel.</summary>
    public Task<IReadOnlyList<TranslatedText>> Translate(
        IReadOnlyList<TranslatableText> texts, string language, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TranslatedText>>(texts.Select(text => new TranslatedText(
            text.Index,
            Word().Replace(text.Text, word => Dictionary.FirstOrDefault(pair => Of(pair, language).Equals(word.Value, StringComparison.OrdinalIgnoreCase)) is { French: not null } pair
                ? Cased(word.Value, language == "en" ? pair.English : pair.French)
                : word.Value))).ToList());

    private static string Of((string French, string English) pair, string language) => language == "en" ? pair.French : pair.English;

    private static string Cased(string original, string word) => char.IsUpper(original[0]) ? Capitalize(word) : word;

    private static readonly (string French, string English)[] Dictionary =
    [
        ("les", "the"), ("des", "of"), ("et", "and"), ("pour", "for"), ("avec", "with"), ("sur", "at"), ("par", "by"), ("depuis", "from"),
        ("comptable", "accountant"), ("secrétaire", "secretary"), ("assistante", "assistant"), ("administrative", "administrative"),
        ("accueil", "welcome"), ("clients", "customers"), ("saisie", "entry"), ("factures", "invoices"), ("bancaires", "banking"),
        ("français", "French"), ("anglais", "English"), ("licence", "degree"), ("comptabilité", "accounting"),
    ];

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

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"\d{1,2}")]
    private static partial Regex Digits();

    [GeneratedRegex(@"\p{L}{5,}")]
    private static partial Regex LongWord();
}