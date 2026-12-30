using System.Globalization;

using CvIa.Domain.Cv;
using CvIa.Domain.Documents;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>Un lien : l'adresse courte affichée et l'adresse ouverte.</summary>
internal sealed record CvContentLink(string Label, string Url);

/// <summary>Une entrée d'une section : un poste, un diplôme, un projet, ou un simple paragraphe.</summary>
internal sealed record CvEntry(string Heading, string Detail, string Period, string Text, IReadOnlyList<string> Bullets);

/// <summary>
/// Une section du CV mise à plat. <paramref name="Items"/> : une liste courte (compétences, langues, informations personnelles) ;
/// <paramref name="Side"/> : rangée dans la colonne latérale par le modèle « modern ».
/// </summary>
internal sealed record CvSection(string Title, IReadOnlyList<CvEntry> Entries, IReadOnlyList<string> Items, bool Side);

/// <summary>Le CV à mettre en page, sans rien du modèle : le même contenu sert au PDF et au Word. Les sections vides sont omises.</summary>
internal sealed record CvContent(string FullName, string Headline, IReadOnlyList<string> Contact, IReadOnlyList<CvSection> Sections)
{
    /// <summary>UC-108 R7 : les liens allumés, à la suite du contact.</summary>
    public IReadOnlyList<CvContentLink> Links { get; init; } = [];

    public static CvContent From(CvPrintable printable, CvTitles titles)
    {
        var cv = printable.Document;
        var identity = cv.Identity;
        var contact = new[] { identity.Phone, identity.Email, identity.City }.Where(HasText).ToList();
        var present = titles["Present"];

        var isEuropass = printable.Order == CvSectionOrder.Europass;

        var sections = new List<CvSection>();
        if (isEuropass)
        {
            AddPersonalDetails();
        }

        Add(sections, titles[printable.SummaryTitle.ToString()], HasText(cv.Summary) ? [Paragraph(cv.Summary)] : []);
        Add(sections, titles["Experience"], [.. cv.Experiences.Select(e => new CvEntry(
            e.Title, Join(e.Company, e.City), Period(e.Start, e.End, present, titles.Culture), "", [.. e.Missions.Where(HasText)]))]);
        Add(sections, titles["Education"], [.. cv.Educations.Select(e => new CvEntry(e.Degree, Join(e.School, e.City), e.Year, "", []))]);
        if (isEuropass)
        {
            AddLanguages(titles["LanguageSkills"]);
        }

        AddItems(sections, titles["Skills"], cv.Skills, side: true);
        if (!isEuropass)
        {
            AddLanguages(titles["Languages"]);
        }

        Add(sections, titles["Projects"], [.. cv.Projects.Select(p => new CvEntry(p.Name, "", "", p.Description, []))]);
        Add(sections, titles["Volunteering"], [.. cv.Volunteering.Select(v => new CvEntry(v.Role, v.Organization, "", v.Description, []))]);
        if (!isEuropass)
        {
            AddPersonalDetails();
        }

        AddItems(sections, titles["Interests"], cv.Interests, side: true);
        Add(sections, titles["Referees"], [.. cv.Referees.Select(r => new CvEntry(r.Name, Join(r.Role, r.Organization), "", r.Contact, []))]);

        return new CvContent(identity.FullName, identity.Headline, contact, sections)
        {
            // Relus : un fichier ne porte jamais un lien d'un autre schéma que https.
            Links = [.. cv.Links.Where(link => link.OnCv).Select(link => CvLinks.TryRead(link.Url, out var url) ? new CvContentLink(CvLinks.Shown(url), url) : null).OfType<CvContentLink>()],
        };

        void AddPersonalDetails() => AddItems(sections, titles["PersonalDetails"], PersonalDetails(identity, titles), side: true);

        void AddLanguages(string title) =>
            AddItems(sections, title, [.. cv.Languages.Select(l => HasText(l.Level) ? $"{l.Name} ({l.Level})" : l.Name)], side: true);
    }

    private static List<string> PersonalDetails(CvIdentity identity, CvTitles titles)
    {
        var details = new List<string>();
        if (DateOnly.TryParseExact(identity.BirthDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var birth))
        {
            details.Add($"{titles["BirthDate"]} : {birth.ToString("d MMMM yyyy", titles.Culture)}");
        }

        if (HasText(identity.Nationality))
        {
            details.Add($"{titles["Nationality"]} : {identity.Nationality}");
        }

        if (HasText(identity.MaritalStatus))
        {
            details.Add($"{titles["MaritalStatus"]} : {identity.MaritalStatus}");
        }

        return details;
    }

    /// <summary>« 2021-03 » devient « 03/2021 » ; une fin vide, « aujourd'hui ».</summary>
    private static string Period(string start, string end, string present, CultureInfo culture)
    {
        if (!HasText(start) && !HasText(end))
        {
            return "";
        }

        return $"{Month(start, culture)} - {(HasText(end) ? Month(end, culture) : present)}";
    }

    private static string Month(string value, CultureInfo culture) =>
        DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month.ToString("MM/yyyy", culture)
            : value;

    private static CvEntry Paragraph(string text) => new("", "", "", text, []);

    private static string Join(string first, string second) => string.Join(", ", new[] { first, second }.Where(HasText));

    private static bool HasText(string value) => !string.IsNullOrWhiteSpace(value);

    private static void Add(List<CvSection> sections, string title, IReadOnlyList<CvEntry> entries)
    {
        if (entries.Count > 0)
        {
            sections.Add(new CvSection(title, entries, [], Side: false));
        }
    }

    private static void AddItems(List<CvSection> sections, string title, IReadOnlyList<string> items, bool side)
    {
        var shown = items.Where(HasText).ToList();
        if (shown.Count > 0)
        {
            sections.Add(new CvSection(title, [], shown, side));
        }
    }
}