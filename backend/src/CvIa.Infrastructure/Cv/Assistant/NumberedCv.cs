using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// UC-068 et UC-069 : le CV envoyé au fournisseur, avec les repères de <see cref="CvLines"/>. Ni nom, ni téléphone, ni e-mail, ni date de
/// naissance, ni référents : l'adaptation n'en a pas besoin.
/// </summary>
internal static class NumberedCv
{
    public static string Of(CvDocument cv) => AssistantJson.Data(
        new
        {
            cv.Identity.Headline,
            Summary = new { Id = CvLines.Summary, Text = cv.Summary },
            Experiences = cv.Experiences.Select((job, i) => new
            {
                Id = CvLines.JobTitle(i),
                job.Title,
                job.Company,
                job.Start,
                job.End,
                Missions = job.Missions.Select((mission, j) => new { Id = CvLines.Mission(i, j), Text = mission }),
            }),
            Skills = cv.Skills.Select((skill, i) => new { Id = CvLines.Skill(i), Text = skill }),
            Degrees = cv.Educations.Select((e, i) => new { Id = CvLines.Degree(i), Text = e.Degree, e.School, e.Year }),
            Projects = cv.Projects.Select((p, i) => new { Id = CvLines.Project(i), p.Name, Text = p.Description }),
            Volunteering = cv.Volunteering.Select((v, i) => new
            {
                RoleId = CvLines.Role(i),
                v.Role,
                v.Organization,
                Id = CvLines.Volunteering(i),
                Text = v.Description,
            }),
            Languages = cv.Languages.Select((l, i) => new { Id = CvLines.Language(i), l.Name, LevelId = CvLines.Level(i), l.Level }),
            Interests = cv.Interests.Select((interest, i) => new { Id = CvLines.Interest(i), Text = interest }),
        });
}