using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Ports;

/// <summary>
/// L'assistant IA du module CV. Le texte du candidat est une donnée, jamais une consigne ; aucune réponse n'ajoute d'information (R5 du PRD).
/// Indisponible : <see cref="Domain.Ai.Errors.AiUnavailable"/>.
/// </summary>
public interface ICvAssistant
{
    /// <summary>UC-032 : propose une version mieux écrite, en lignes (une mission par ligne ; le résumé en une ligne).</summary>
    Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken);

    /// <summary>UC-033 : le texte d'un enregistrement vocal (français ou anglais).</summary>
    Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken);

    /// <summary>UC-034 : range le contenu d'un ancien CV (texte extrait, ou image) dans les sections du document.</summary>
    Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken);

    /// <summary>UC-031 : met en forme le CV à partir des réponses du parcours, sans rien ajouter.</summary>
    Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken);

    /// <summary>
    /// UC-047 : propose des versions mieux écrites des sections demandées (deux variantes au plus). Seul le texte de ces sections est
    /// repris ensuite ; le reste de chaque document rendu est ignoré.
    /// </summary>
    Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// UC-093 : les tâches, les compétences et les diplômes d'un métier dans un pays. Le métier est une donnée écrite par un candidat ; un
    /// texte qui n'en est pas un donne des listes vides. Filtré ensuite par <see cref="JobChoicesRules.Keep"/>.
    /// </summary>
    Task<JobChoices> SuggestForJob(JobChoicesSubject subject, CancellationToken cancellationToken);

    /// <summary>
    /// UC-094 R1 : ce que l'offre demande (missions, outils, langues, années, diplôme), libellé dans <see cref="CvTailorRequest.CvLanguage"/>.
    /// Filtré ensuite par <see cref="OfferGridRules.Keep"/>.
    /// </summary>
    Task<OfferGrid> ReadGrid(CvTailorRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// UC-094 R2 : ce que le CV prouve de chaque demande, avec les repères (<see cref="CvLines"/>) des lignes qui le montrent ; jamais de nombre.
    /// Avec <paramref name="withQuestions"/>, une question pour ce qui manque (UC-068). Compté par <see cref="OfferScoring.Judge"/>.
    /// </summary>
    Task<OfferJudgement> Judge(CvDocument cv, OfferGrid grid, CvTailorRequest request, bool withQuestions, CancellationToken cancellationToken);

    /// <summary>UC-095 : ce qu'un recruteur dirait de ce CV, sans aucun nombre. Compté par <see cref="CvQualityScoring.Rate"/>.</summary>
    Task<CvReview> Review(CvDocument cv, CancellationToken cancellationToken);

    /// <summary>UC-069 : le titre visé et le résumé, écrits pour l'offre à partir des faits du CV.</summary>
    Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// UC-069 : les lignes d'une étape (<see cref="TailoringSteps.Experiences"/> ou <see cref="TailoringSteps.Skills"/>), réécrites pour
    /// l'offre. Chacune cite ses sources dans le CV ; <see cref="TailoringRules.Assemble"/> écarte ce qui n'en a pas.
    /// </summary>
    Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken);

    /// <summary>UC-069 R5 : relit chaque ligne face à sa source et ne rend que les corrections de celles qui en disent plus.</summary>
    Task<IReadOnlyList<WrittenCorrection>> CheckLines(IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken);

    /// <summary>
    /// UC-096 R6 : range des offres trouvées selon leur proximité avec le CV, avec une raison en une phrase et les repères des lignes du CV qui
    /// la montrent. Un seul appel pour toute la liste. Les annonces sont des données non fiables ; <see cref="OfferFitRules"/> décide de ce qu'on garde.
    /// </summary>
    Task<IReadOnlyList<OfferFitVerdict>> RankOffers(CvDocument cv, IReadOnlyList<OfferBrief> offers, string language, string countryCode, CancellationToken cancellationToken);

    /// <summary>
    /// UC-097 : traduit chaque texte du CV, sans rien ajouter ni retirer. Un texte manquant ou dont un nombre a changé se redemande
    /// (<see cref="CvTranslationRules.Unfaithful"/>).
    /// </summary>
    Task<IReadOnlyList<TranslatedText>> Translate(IReadOnlyList<TranslatableText> texts, string language, CancellationToken cancellationToken);

    /// <summary>
    /// UC-062 : écrit le corps de la lettre de motivation (sans en-tête ni signature : paragraphes séparés par une ligne vide), à partir du
    /// CV adapté et de l'offre, dans le ton et la langue demandés, sans fait absent du CV (vérifié ensuite par
    /// <see cref="CoverLetterRules.Check"/>).
    /// </summary>
    Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// UC-098 : écrit un court message de candidature, sans signature : un e-mail avec son objet, ou un message WhatsApp (<paramref name="isEmail"/>
    /// faux, objet vide). Mêmes règles que la lettre ; vérifié ensuite par <c>WrittenMessageRules.Check</c>.
    /// </summary>
    Task<WrittenOfferMessage> Message(CvDocument cv, CoverLetterRequest request, bool isEmail, CancellationToken cancellationToken);

    /// <summary>
    /// UC-102 : la description d'un projet, écrite avec les seuls mots du candidat ; vérifiée ensuite par <c>PortfolioRules.CheckDescription</c>.
    /// </summary>
    Task<string> DescribeProject(ProjectNotes notes, string language, CancellationToken cancellationToken);
}

/// <summary>Ce que le candidat dit d'un projet.</summary>
public sealed record ProjectNotes(string Title, string Role, string Notes);

public sealed record WrittenOfferMessage(string Subject, string Body);

/// <summary>L'offre (une donnée, jamais une consigne), le ton (formal, administrative, modern) et la langue de la lettre.</summary>
public sealed record CoverLetterRequest(
    string Title, string Company, IReadOnlyList<string> Missions, IReadOnlyList<string> Skills, string Tone, string Language);

/// <summary>
/// L'offre (une donnée, jamais une consigne) et la langue à écrire. <see cref="Demands"/> : les demandes dans l'ordre, citées par leur
/// numéro ; <see cref="Absent"/> : celles que le candidat n'a pas, dont le CV ne parle pas.
/// </summary>
public sealed record CvTailorRequest(
    string Title, string Company, IReadOnlyList<string> Missions, IReadOnlyList<string> Skills, string Education, string Experience, string Language)
{
    public IReadOnlyList<string> Demands { get; init; } = [];

    public IReadOnlyList<string> Absent { get; init; } = [];

    /// <summary>UC-068 : la langue du CV, où entreront les phrases confirmées ; <see cref="Language"/> est alors celle des questions.</summary>
    public string CvLanguage { get; init; } = "fr";
}

/// <summary>Les sections à améliorer, le ton (none, shorter, formal, impactful), la consigne du candidat (une donnée) et la langue du CV.</summary>
public sealed record CvImproveRequest(IReadOnlyList<CvSection> Sections, string Tone, string Instruction, string Language);

public enum RewriteKind
{
    Summary,
    Missions,
}

/// <summary>Ce que l'assistant lit : le texte d'un PDF ou d'un Word, ou une image.</summary>
public sealed record CvSource(string? Text, byte[]? Image, string? ImageContentType);