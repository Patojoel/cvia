namespace CvIa.Domain.Cv;

/// <summary>
/// UC-035 (CVG-05) : la note de qualité d'un CV sur 100 et 3 à 5 conseils, du plus rentable au moins rentable. Calcul pur, sans IA :
/// gratuit et recalculé à chaque lecture (R10). Un conseil est un code, traduit par le front.
/// </summary>
public sealed record CvScore(int Value, IReadOnlyList<string> Tips)
{
    public const int MinTips = 3;
    public const int MaxTips = 5;

    // Conseils toujours utiles, ajoutés quand le CV a peu de manques.
    private static readonly string[] GeneralTips = ["TAILOR_TO_EACH_OFFER", "PROOFREAD", "KEEP_IT_SHORT"];

    public static CvScore Of(CvDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var gaps = new List<(string Tip, int Points)>();
        var score = 0;

        void Check(bool met, int points, string tip)
        {
            if (met)
            {
                score += points;
            }
            else
            {
                gaps.Add((tip, points));
            }
        }

        var identity = document.Identity;
        var identityComplete = Filled(identity.FullName) && Filled(identity.Headline) && Filled(identity.City)
            && (Filled(identity.Phone) || Filled(identity.Email));
        Check(identityComplete, 15, "COMPLETE_IDENTITY");

        Check(Filled(document.Summary), 10, "ADD_SUMMARY");
        Check(document.Summary.Trim().Length >= 150, 5, "LENGTHEN_SUMMARY");

        var experiences = document.Experiences;
        Check(experiences.Count > 0, 15, "ADD_EXPERIENCE");
        Check(experiences.Count > 0 && experiences.All(e => e.Missions.Count(Filled) >= 2), 10, "DETAIL_MISSIONS");
        Check(experiences.Any(e => e.Missions.Any(m => m.Any(char.IsDigit))), 10, "QUANTIFY_ACHIEVEMENT");

        Check(document.Educations.Count > 0, 10, "ADD_EDUCATION");
        Check(document.Skills.Count(Filled) >= 5, 10, "ADD_SKILLS");
        Check(document.Languages.Count > 0 && document.Languages.All(l => Filled(l.Level)), 10, "ADD_LANGUAGE_LEVEL");
        Check(document.Projects.Count + document.Volunteering.Count > 0, 5, "ADD_PROJECT");

        var tips = gaps
            .OrderByDescending(gap => gap.Points)
            .Select(gap => gap.Tip)
            .Take(MaxTips)
            .ToList();
        tips.AddRange(GeneralTips.Take(Math.Max(0, MinTips - tips.Count)));
        return new CvScore(score, tips);
    }

    private static bool Filled(string value) => !string.IsNullOrWhiteSpace(value);
}