namespace CvIa.Application.JobApplications;

/// <summary>
/// Le message proposé, à relire. <see cref="Channel"/> : la manière proposée d'après l'annonce. <see cref="RecipientEmail"/> et
/// <see cref="RecipientPhone"/> : vides si l'annonce ne les donne pas. <see cref="OfferUrl"/> : la page que l'annonce donne pour postuler, pour
/// y chercher un contact. <see cref="HasLetter"/> : la lettre du CV adapté est écrite.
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
    bool HasLetter);