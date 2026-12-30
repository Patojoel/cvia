namespace CvIa.Application.JobApplications.Queries.ListMyOffers;

/// <summary>Une offre du tableau « Mes offres ».</summary>
/// <param name="Id">L'id de l'offre, le même avant et après son ouverture.</param>
/// <param name="Origin">search (trouvée par une recherche), alert (reçue d'une alerte) ou own (donnée par le candidat).</param>
/// <param name="SearchId">La recherche qui l'a trouvée, ou <c>null</c>.</param>
/// <param name="IsOpened">Vrai si sa fiche est lue : on peut adapter un CV et postuler sans l'ouvrir d'abord.</param>
/// <param name="Title">Le poste.</param>
/// <param name="Company">L'employeur, ou vide.</param>
/// <param name="Location">Le lieu, ou vide.</param>
/// <param name="CountryCode">Le pays où elle a été cherchée, ou vide si on ne le sait pas.</param>
/// <param name="IsRemote">Vrai si le poste se fait à distance.</param>
/// <param name="PostedOn">Sa date de parution, ou <c>null</c>.</param>
/// <param name="Deadline">La date limite pour postuler, ou <c>null</c>.</param>
/// <param name="AddedAt">Quand elle est arrivée dans le tableau.</param>
/// <param name="Url">L'adresse de l'annonce, ou vide.</param>
/// <param name="Source">Le site de l'annonce, ou vide.</param>
/// <param name="Level">very_close, close, far, ou <c>null</c> si elle n'a pas été comparée au CV.</param>
/// <param name="Reason">Pourquoi, en une phrase, ou vide.</param>
/// <param name="Step">new, to_send, sent ou answered.</param>
/// <param name="TailoredCvId">Le CV adapté prêt à partir, ou <c>null</c>.</param>
/// <param name="Application">Sa candidature, ou <c>null</c> si rien n'est parti.</param>
public sealed record MyOfferReadModel(
    Guid Id,
    string Origin,
    Guid? SearchId,
    bool IsOpened,
    string Title,
    string Company,
    string Location,
    string CountryCode,
    bool IsRemote,
    DateOnly? PostedOn,
    DateOnly? Deadline,
    DateTimeOffset AddedAt,
    string Url,
    string Source,
    string? Level,
    string Reason,
    string Step,
    Guid? TailoredCvId,
    OfferApplicationReadModel? Application);

/// <summary>Où en est la candidature d'une offre.</summary>
/// <param name="Id">L'id de la candidature.</param>
/// <param name="Stage">sent, interview, refused ou accepted.</param>
/// <param name="InterviewAt">La date de l'entretien, s'il est noté.</param>
/// <param name="LastSentAt">Le dernier envoi, relance comprise.</param>
/// <param name="IsFollowUpDue">Vrai après 7 jours sans réponse.</param>
public sealed record OfferApplicationReadModel(Guid Id, string Stage, DateTimeOffset? InterviewAt, DateTimeOffset LastSentAt, bool IsFollowUpDue);