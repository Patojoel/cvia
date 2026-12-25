namespace CvIa.Domain.Cv;

/// <summary>
/// UC-095 : ce que l'assistant dit d'un CV, sans aucun nombre. <see cref="Title"/> : clear, vague ou meaningless. <see cref="Summary"/> : specific,
/// generic, meaningless ou missing. <see cref="Skills"/> : coherent, partly, unrelated ou missing. <see cref="Language"/> : clean, some_errors ou
/// many_errors. <see cref="Precise"/> : les missions qui disent combien, à quelle fréquence, avec quel outil ou pour qui.
/// </summary>
public sealed record CvReview(
    string Title, string Summary, IReadOnlyList<WeakLine> Weak, IReadOnlyList<string> Precise, string Skills, string Language);

/// <summary>Une ligne à reprendre (son repère) et pourquoi : vague, meaningless, spelling ou duplicate.</summary>
public sealed record WeakLine(string Line, string Problem);

/// <summary>R11 : une partie du score du CV global.</summary>
public sealed record CvQualityPart(string Code, int Points, int Max);

/// <summary>
/// R12 : ce qui est à reprendre, du plus coûteux au moins coûteux. <see cref="Code"/> : un code traduit par le front ; <see cref="Section"/> : la
/// section de l'éditeur ; <see cref="Text"/> : la ligne en cause, ou vide.
/// </summary>
public sealed record CvWeakness(string Code, string Section, string Text);

/// <summary>UC-095 : la note d'un CV sur 100, ses neuf parties et ce qui est à reprendre.</summary>
public sealed record CvQuality(IReadOnlyList<CvQualityPart> Parts, IReadOnlyList<CvWeakness> Weaknesses)
{
    public int Value() => Parts.Sum(part => part.Points);
}

/// <summary>R11 à R15 : l'assistant lit, le code compte.</summary>
public static class CvQualityScoring
{
    public const int MaxWeaknesses = 6;

    /// <summary>Un CV où rien n'a de sens ne gagne rien parce qu'il est rempli.</summary>
    private const int NonsenseCap = 2;

    private const int MissionsPerJob = 3;
    private const int MaxText = 200;

    public static CvQuality Rate(CvDocument cv, CvReview review)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(review);
        var weaknesses = new List<(int Cost, CvWeakness Weakness)>();
        var parts = new List<CvQualityPart>();

        void Add(string code, double ratio, int max, params (string Code, string Section, string Text)[] ifLow)
        {
            var points = (int)Math.Round(max * Math.Clamp(ratio, 0, 1), MidpointRounding.AwayFromZero);
            parts.Add(new CvQualityPart(code, points, max));
            weaknesses.AddRange(points == max ? [] : ifLow.Select(w => (max - points, new CvWeakness(w.Code, w.Section, w.Text))));
        }

        var identity = cv.Identity;
        var contact = new[] { Filled(identity.FullName), Filled(identity.City), Filled(identity.Phone) || Filled(identity.Email) };
        Add("contact", contact.Count(ok => ok) / 3.0, 10, ("CONTACT_MISSING", "identity", ""));
        var title = Filled(identity.Headline) ? review.Title : "missing";
        Add("title", title switch { "clear" => 1, "vague" => 0.5, _ => 0 }, 10,
            (title switch { "missing" => "TITLE_MISSING", "vague" => "TITLE_VAGUE", _ => "TITLE_MEANINGLESS" }, "identity", identity.Headline));
        var summary = Filled(cv.Summary) ? review.Summary : "missing";
        Add("summary", summary switch { "specific" => 1, "generic" => 0.4, _ => 0 }, 15,
            (summary switch { "missing" => "SUMMARY_MISSING", "generic" => "SUMMARY_GENERIC", _ => "SUMMARY_MEANINGLESS" }, "summary", Clip(cv.Summary)));

        var done = CvLines.Of(cv).Where(line => line.Id[0] is 'M' or 'P' or 'V').ToList();
        var weak = review.Weak.Where(w => done.Exists(line => line.Id == w.Line)).DistinctBy(w => w.Line).ToDictionary(w => w.Line, w => w.Problem);
        AddMissions();

        var precise = done.Count(line => review.Precise.Contains(line.Id));
        Add("precision", precise / 2.0, 10, done.Count == 0 ? [] : [(precise == 0 ? "NO_FIGURES" : "FEW_FIGURES", "experiences", "")]);
        var jobs = cv.Experiences;
        // Sans emploi, les dates des études comptent à la place (un premier CV n'est pas puni deux fois).
        var dated = jobs.Count > 0 ? jobs.Count(job => Filled(job.Start)) / (double)jobs.Count : cv.Educations.Any(e => Filled(e.Year)) ? 1 : 0;
        Add("dates", dated, 5, jobs.Count > 0 ? ("JOB_DATES_MISSING", "experiences", "") : ("DEGREE_YEAR_MISSING", "educations", ""));
        Add("degree", cv.Educations.Any(e => Filled(e.Degree)) ? 1 : 0, 5, ("DEGREE_MISSING", "educations", ""));
        var skills = cv.Skills.Any(Filled) ? review.Skills : "missing";
        Add("skills", skills switch { "coherent" => 1, "partly" => 0.6, "missing" => 0, _ => 0.2 }, 10,
            (skills switch { "missing" => "SKILLS_MISSING", "partly" => "SKILLS_PARTLY", _ => "SKILLS_UNRELATED" }, "skills", ""));
        Add("language", review.Language switch { "clean" => 1, "some_errors" => 0.6, _ => 0 }, 5, ("LANGUAGE_ERRORS", "experiences", ""));

        var isNonsense = done.Count > 0 && done.TrueForAll(line => weak.GetValueOrDefault(line.Id) == "meaningless");
        return new CvQuality(
            isNonsense ? parts.Select(part => part.Code == "contact" ? part : part with { Points = Math.Min(part.Points, NonsenseCap) }).ToList() : parts,
            weaknesses.OrderByDescending(w => w.Cost).Select(w => w.Weakness).Take(MaxWeaknesses).ToList());

        // Les missions : leur qualité d'abord, puis leur nombre (trois par poste, une par projet ou bénévolat).
        void AddMissions()
        {
            const int max = 30;
            var expected = (MissionsPerJob * cv.Experiences.Count) + cv.Projects.Count + cv.Volunteering.Count;
            if (done.Count == 0)
            {
                Add("missions", 0, max, (expected == 0 ? "NO_EXPERIENCE" : "NO_MISSIONS", "experiences", ""));
                return;
            }

            var good = done.Sum(line => weak.GetValueOrDefault(line.Id) switch { null => 1.0, "vague" => 0.3, "meaningless" => 0, _ => 0.5 }) / done.Count;
            var enough = Math.Min(1, done.Count / (double)Math.Max(1, expected));
            var lines = done.Where(line => weak.ContainsKey(line.Id))
                .Select(line => ($"LINE_{CodeOf(weak[line.Id])}", SectionOf(line), Clip(line.Text)));
            Add("missions", good * (0.6 + (0.4 * enough)), max, [.. lines, .. enough < 1 ? new[] { ("FEW_MISSIONS", "experiences", "") } : []]);
        }
    }

    private static string CodeOf(string problem) => problem switch
    {
        "meaningless" => "MEANINGLESS",
        "spelling" => "SPELLING",
        "duplicate" => "DUPLICATE",
        _ => "VAGUE",
    };

    private static string SectionOf(CvLine line) => line.Id[0] switch { 'P' => "projects", 'V' => "volunteering", _ => "experiences" };

    private static bool Filled(string value) => !string.IsNullOrWhiteSpace(value);

    private static string Clip(string text) => text.Trim() is var trimmed && trimmed.Length <= MaxText ? trimmed : trimmed[..MaxText];
}