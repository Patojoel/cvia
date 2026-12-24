namespace CvIa.Application.JobApplications;

/// <summary>
/// Le message proposé, à relire. <see cref="Channel"/> : la manière proposée d'après l'annonce. <see cref="RecipientEmail"/>,
/// <see cref="RecipientPhone"/> et <see cref="OfferUrl"/> : vides si l'annonce ne les donne pas. <see cref="ReplyTo"/> : l'adresse vérifiée du
/// compte, <c>null</c> sinon (l'e-mail est alors refusé, UC-090 R6).
/// </summary>
public sealed record ApplicationDraftReadModel(
    string Channel,
    string RecipientEmail,
    string RecipientPhone,
    string OfferUrl,
    string Subject,
    string EmailBody,
    string WhatsAppBody,
    string CvLanguage,
    bool HasLetter,
    string? ReplyTo);