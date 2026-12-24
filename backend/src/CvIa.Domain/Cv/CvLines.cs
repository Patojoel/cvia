namespace CvIa.Domain.Cv;

/// <summary>Une ligne du CV que l'assistant peut réécrire ou citer comme preuve, avec son repère (« M0.1 » : poste 0, mission 1).</summary>
public sealed record CvLine(string Id, string Text);

/// <summary>Ce qu'est une ligne écrite par l'assistant (UC-069 R1).</summary>
public static class CvLineKinds
{
    public const string JobTitle = "job_title";
    public const string Mission = "mission";
    public const string Skill = "skill";
    public const string Degree = "degree";
    public const string Project = "project";
    public const string Role = "role";
    public const string Volunteering = "volunteering";
    public const string Language = "language";
    public const string Level = "level";
    public const string Interest = "interest";
}

/// <summary>
/// UC-068 et UC-069 : les repères des lignes d'un CV. L'assistant cite ces repères ; une ligne qui n'en cite aucun de réel ne compte pas.
/// </summary>
public static class CvLines
{
    public const string Summary = "U";

    public static string JobTitle(int job) => $"T{job}";

    public static string Mission(int job, int mission) => $"M{job}.{mission}";

    public static string Skill(int index) => $"S{index}";

    public static string Degree(int index) => $"E{index}";

    public static string Project(int index) => $"P{index}";

    public static string Role(int index) => $"R{index}";

    public static string Volunteering(int index) => $"V{index}";

    public static string Language(int index) => $"L{index}";

    public static string Level(int index) => $"N{index}";

    public static string Interest(int index) => $"I{index}";

    /// <summary>Toutes les lignes non vides, repérées.</summary>
    public static IReadOnlyList<CvLine> Of(CvDocument cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return new[] { new CvLine(Summary, cv.Summary) }
            .Concat(cv.Experiences.SelectMany((job, i) =>
                job.Missions.Select((mission, j) => new CvLine(Mission(i, j), mission)).Prepend(new CvLine(JobTitle(i), job.Title))))
            .Concat(cv.Skills.Select((skill, i) => new CvLine(Skill(i), skill)))
            .Concat(cv.Educations.Select((education, i) => new CvLine(Degree(i), education.Degree)))
            .Concat(cv.Projects.Select((project, i) => new CvLine(Project(i), project.Description.Length > 0 ? project.Description : project.Name)))
            .Concat(cv.Volunteering.SelectMany((v, i) => new[] { new CvLine(Role(i), v.Role), new CvLine(Volunteering(i), v.Description) }))
            .Concat(cv.Languages.SelectMany((l, i) => new[] { new CvLine(Language(i), l.Name), new CvLine(Level(i), l.Level) }))
            .Concat(cv.Interests.Select((interest, i) => new CvLine(Interest(i), interest)))
            .Where(line => line.Text.Trim().Length > 0)
            .ToList();
    }

    /// <summary>UC-068 R1 : l'endroit du CV où se trouve une ligne : la section, et l'entreprise, l'école ou le projet s'il y en a un.</summary>
    public static (string Section, string Place) PlaceOf(CvDocument cv, string id)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentException.ThrowIfNullOrEmpty(id);
        var index = int.TryParse(id.AsSpan(1).ToString().Split('.')[0], out var parsed) ? parsed : 0;
        return id[0] switch
        {
            'T' or 'M' => ("experience", cv.Experiences[index].Company),
            'E' => ("education", cv.Educations[index].School),
            'P' => ("project", cv.Projects[index].Name),
            'R' or 'V' => ("volunteering", cv.Volunteering[index].Organization),
            'L' or 'N' => ("languages", ""),
            'I' => ("interests", ""),
            'S' => ("skills", ""),
            _ => ("summary", ""),
        };
    }
}