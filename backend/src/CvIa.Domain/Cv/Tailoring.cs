namespace CvIa.Domain.Cv;

/// <summary>Une ligne écrite par l'assistant : son genre, son texte, les repères du CV dont elle vient et la demande de l'offre visée.</summary>
public sealed record WrittenLine(string Kind, string Text, IReadOnlyList<string> From, int? Demand);

/// <summary>Le titre visé et le résumé écrits par l'assistant.</summary>
public sealed record WrittenProfile(string Headline, string Summary);

/// <summary>Ce que l'assistant a écrit jusqu'ici ; <see cref="Profile"/> vide tant que le titre et le résumé ne sont pas écrits.</summary>
public sealed record WrittenCv(WrittenProfile? Profile, IReadOnlyList<WrittenLine> Lines)
{
    public static WrittenCv Empty { get; } = new(null, []);
}

/// <summary>Une ligne à relire (UC-069 R5) : sa source dans le CV et ce qui a été écrit.</summary>
public sealed record WrittenClaim(int Index, string Source, string Text);

/// <summary>La relecture d'une ligne qui dépassait sa source : la version fidèle, ou vide pour revenir au texte d'origine.</summary>
public sealed record WrittenCorrection(int Index, string Text);

/// <summary>Une phrase entrée au CV global par une réponse du candidat (UC-068 R5), et le niveau répondu.</summary>
public sealed record ConfirmedLine(string Text, string Level);

/// <summary>
/// L'offre vue par l'adaptation : le poste, les demandes dans l'ordre, celles que le candidat n'a pas confirmées (<see cref="Absent"/>) et les
/// phrases qu'il a confirmées.
/// </summary>
public sealed record TailoringContext(
    string OfferTitle, IReadOnlyList<string> Demands, IReadOnlyList<string> Absent, IReadOnlyList<ConfirmedLine> Confirmed)
{
    /// <summary>
    /// Le CV change de langue : un nom traduit (« Cameroun », « Cameroon ») n'est pas un nom inventé, seule la relecture (UC-069 R5) en juge.
    /// </summary>
    public bool IsTranslated { get; init; }

    /// <summary>UC-108 R5 : les sites que l'offre demande (<see cref="CvLinkSites.AskedBy"/>) ; leurs liens sont montrés.</summary>
    public IReadOnlyList<string> AskedLinks { get; init; } = [];
}

/// <summary>
/// UC-069 R10 : un changement. <see cref="Entry"/> : le poste concerné pour une mission ou un intitulé. <see cref="Before"/> vide : la ligne
/// n'était pas dans l'ancien CV. La raison est la demande de l'offre (<see cref="Demand"/>) ou la réponse du candidat (<see cref="Answer"/>).
/// </summary>
public sealed record TailoringChange(
    string Section, int Entry, IReadOnlyList<string> Before, IReadOnlyList<string> After, string? Demand = null, string? Answer = null);

/// <summary>Le CV adapté et la liste de ses changements.</summary>
public sealed record TailoringResult(CvDocument Document, IReadOnlyList<TailoringChange> Changes);

/// <summary>Le CV global au moment de l'adaptation et les changements faits : pour comparer, revenir en arrière et mettre à jour (UC-067).</summary>
public sealed record TailoredCvSource(CvDocument Original, IReadOnlyList<TailoringChange> Changes);

/// <summary>Les parties d'un changement. Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class TailoringSections
{
    public const string Headline = "headline";
    public const string Summary = "summary";
    public const string JobTitle = "job_title";
    public const string Mission = "mission";
    public const string Skills = "skills";
    public const string Educations = "educations";
    public const string Projects = "projects";
    public const string Volunteering = "volunteering";
    public const string Languages = "languages";
    public const string Interests = "interests";
}

/// <summary>UC-069 R9 : les étapes de l'adaptation, dans l'ordre. Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class TailoringSteps
{
    public const string Profile = "profile";
    public const string Experiences = "experiences";
    public const string Skills = "skills";

    public static readonly IReadOnlyList<string> All = [Profile, Experiences, Skills];
}