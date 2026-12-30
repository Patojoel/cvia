using CvIa.Domain.Cv;

namespace CvIa.Domain.Portfolios;

/// <summary>Ce que le candidat a réglé et qui change ce que son CV montre sur le site.</summary>
public sealed record SiteChoices(IReadOnlyList<string> HiddenSections, string Headline, string Intro, bool ShowsPhone);

/// <summary>Le nom, le métier, la ville et le contact. <paramref name="Phone"/> est vide tant que le candidat ne le montre pas.</summary>
public sealed record SiteIdentity(string FullName, string Headline, string City, string Phone, string Email);

/// <summary>Un poste, sans ses missions.</summary>
public sealed record SiteExperience(string Title, string Company, string City, string Start, string End);

public sealed record SiteEducation(string Degree, string School, string City, string Year);

/// <summary>Un lien ; <paramref name="Site"/> : le code de <see cref="CvLinkSites.Of"/>.</summary>
public sealed record SiteLink(string Url, string Site);

/// <summary>
/// UC-109 R3 à R5, UC-110 R6 : la part du CV montrée sur le site. Seuls ces champs sortent : ni date de naissance, ni nationalité, ni
/// situation familiale, ni référents, ni missions.
/// </summary>
public sealed record SiteContent(
    SiteIdentity Identity, string Headline, string Intro, IReadOnlyList<string> Skills,
    IReadOnlyList<SiteExperience> Experiences, IReadOnlyList<SiteEducation> Educations, IReadOnlyList<SiteLink> Links)
{
    public static SiteContent Of(CvDocument cv, SiteChoices choices)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(choices);
        var identity = CvPrivacy.ForPublic(cv, choices.ShowsPhone).Identity;
        bool Shows(string section) => !choices.HiddenSections.Contains(section);
        var showsPath = Shows(PortfolioSections.Path);
        return new SiteContent(
            new SiteIdentity(identity.FullName, identity.Headline, identity.City, identity.Phone, identity.Email),
            choices.Headline.Length > 0 ? choices.Headline : identity.Headline,
            !Shows(PortfolioSections.About) ? "" : choices.Intro.Length > 0 ? choices.Intro : cv.Summary,
            Shows(PortfolioSections.Skills) ? cv.Skills : [],
            showsPath ? [.. cv.Experiences.Select(e => new SiteExperience(e.Title, e.Company, e.City, e.Start, e.End))] : [],
            showsPath ? [.. cv.Educations.Select(e => new SiteEducation(e.Degree, e.School, e.City, e.Year))] : [],
            // UC-108 R4 : tous les liens, allumés ou non sur les CV.
            Shows(PortfolioSections.Links) ? [.. cv.Links.Select(l => new SiteLink(l.Url, CvLinkSites.Of(l.Url)))] : []);
    }
}