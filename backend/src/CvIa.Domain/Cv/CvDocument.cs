namespace CvIa.Domain.Cv;

/// <summary>
/// Le contenu d'un CV, section par section (CVG-01 : 9 sections). Un texte absent est une chaîne vide, une section passée est une liste vide
/// (UC-031 R3). Les bornes de taille sont vérifiées par <see cref="CvDocumentRules.Validate"/>, y compris sur une sortie IA.
/// </summary>
public sealed record CvDocument(
    CvIdentity Identity,
    string Summary,
    IReadOnlyList<CvExperience> Experiences,
    IReadOnlyList<CvEducation> Educations,
    IReadOnlyList<string> Skills,
    IReadOnlyList<CvLanguage> Languages,
    IReadOnlyList<CvProject> Projects,
    IReadOnlyList<CvVolunteering> Volunteering,
    IReadOnlyList<string> Interests)
{
    /// <summary>
    /// La version du format, enregistrée avec le contenu (colonne <c>schema_version</c>). Version 2 (UC-045) : date de naissance, nationalité,
    /// situation familiale et référents, facultatifs ; un document de version 1 se lit avec ces champs vides. Version 3 (UC-108) : les liens.
    /// </summary>
    public const int SchemaVersion = 3;

    /// <summary>UC-045 : les référents (« Referees »), affichés par le format Afrique anglophone.</summary>
    public IReadOnlyList<CvReferee> Referees { get; init; } = [];

    /// <summary>UC-108 : les liens professionnels (LinkedIn, GitHub…).</summary>
    public IReadOnlyList<CvLink> Links
    {
        get => _links ?? [];
        init => _links = value;
    }

    /// <summary>
    /// Un document envoyé sans la rubrique « liens » (écran d'avant UC-108) ne l'efface pas : il reprend ceux de <paramref name="previous"/>.
    /// Une liste vide envoyée les retire.
    /// </summary>
    public CvDocument KeepingLinksOf(CvDocument previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        return _links is null ? this with { Links = previous.Links } : this;
    }

    private readonly IReadOnlyList<CvLink>? _links;

    public static CvDocument Empty { get; } = new(CvIdentity.Empty, "", [], [], [], [], [], [], []);
}

/// <summary>
/// L'identité. <paramref name="BirthDate"/> : « 1998-04-12 » ou vide. Date de naissance, nationalité et situation familiale ne sont
/// affichées que par les formats où c'est l'usage (UC-045 R2).
/// </summary>
public sealed record CvIdentity(
    string FullName,
    string Headline,
    string City,
    string Phone,
    string Email,
    string BirthDate = "",
    string Nationality = "",
    string MaritalStatus = "")
{
    public static CvIdentity Empty { get; } = new("", "", "", "", "");
}

/// <summary>Un poste. <paramref name="Start"/> et <paramref name="End"/> : « 2022 » ou « 2022-01 » ; une fin vide = poste actuel.</summary>
public sealed record CvExperience(string Title, string Company, string City, string Start, string End, IReadOnlyList<string> Missions);

public sealed record CvEducation(string Degree, string School, string City, string Year);

public sealed record CvLanguage(string Name, string Level);

public sealed record CvProject(string Name, string Description);

public sealed record CvVolunteering(string Role, string Organization, string Description);

/// <summary>Un référent : une personne qui peut recommander le candidat.</summary>
public sealed record CvReferee(string Name, string Role, string Organization, string Contact);

/// <summary>Un lien professionnel. <paramref name="OnCv"/> : montré sur les CV (allumé au départ, UC-108 R3).</summary>
public sealed record CvLink(string Url, bool OnCv = true);