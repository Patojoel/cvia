namespace CvIa.Application.JobSearches.Queries.GetMyJobSearch;

/// <summary>Une recherche d'offres.</summary>
/// <param name="Id">L'id de la recherche.</param>
/// <param name="Job">Le métier cherché.</param>
/// <param name="Town">La ville, ou vide pour tout le pays.</param>
/// <param name="CountryCode">Le pays cherché (ex. CM), ou vide pour partout dans le monde.</param>
/// <param name="IsRemote">Vrai si seules des offres à distance ont été cherchées.</param>
/// <param name="From">Le début de la période choisie, ou <c>null</c> pour les 30 derniers jours.</param>
/// <param name="To">La fin de la période choisie, ou <c>null</c>.</param>
/// <param name="TailoredCvId">Le CV adapté de départ, ou <c>null</c> pour le CV global.</param>
/// <param name="Status">searching, ready ou failed.</param>
/// <param name="ErrorCode">Si failed : <c>NO_JOB_FOUND</c>, <c>JOB_SEARCH_UNAVAILABLE</c>… Les crédits sont déjà rendus.</param>
/// <param name="RequestedAt">Quand la recherche a été demandée.</param>
/// <param name="RequestedOffers">Combien d'offres ont été demandées.</param>
/// <param name="Price">UC-112 R2 : les crédits pris pour les offres trouvées ; ceux réservés tant que la recherche n'est pas prête.</param>
/// <param name="RefundedCredits">UC-112 R2 : les crédits rendus, faute d'avoir trouvé toutes les offres demandées.</param>
/// <param name="Offers">Les offres, de la plus proche à la plus éloignée ; vide tant que la recherche n'est pas prête.</param>
public sealed record JobSearchReadModel(
    Guid Id,
    string Job,
    string Town,
    string CountryCode,
    bool IsRemote,
    DateOnly? From,
    DateOnly? To,
    Guid? TailoredCvId,
    string Status,
    string? ErrorCode,
    DateTimeOffset RequestedAt,
    int RequestedOffers,
    int Price,
    int RefundedCredits,
    IReadOnlyList<FoundOfferReadModel> Offers);

/// <summary>Une offre trouvée.</summary>
/// <param name="Id">L'id du résultat ; celui de l'offre une fois ouverte.</param>
/// <param name="Title">Le poste.</param>
/// <param name="Company">L'employeur, ou vide s'il ne donne pas son nom.</param>
/// <param name="Location">Le lieu, ou vide.</param>
/// <param name="IsRemote">Vrai si le poste se fait à distance ; faux aussi quand l'annonce n'en dit rien.</param>
/// <param name="Excerpt">Le début de l'annonce.</param>
/// <param name="IsShort">R9 : l'annonce est trop courte pour adapter un CV ; il faut coller le texte complet.</param>
/// <param name="Url">L'adresse de l'annonce, toujours en https.</param>
/// <param name="Source">Le site d'où elle vient.</param>
/// <param name="PostedOn">Sa date de parution, ou <c>null</c> si le site ne la donne pas.</param>
/// <param name="Level">very_close, close, far, ou <c>null</c> si l'offre n'a pas pu être comparée au CV.</param>
/// <param name="Reason">La raison en une phrase, ou vide.</param>
/// <param name="IsOpened">Vrai si elle est déjà dans « Mes offres ».</param>
public sealed record FoundOfferReadModel(
    Guid Id,
    string Title,
    string Company,
    string Location,
    bool IsRemote,
    string Excerpt,
    bool IsShort,
    string Url,
    string Source,
    DateOnly? PostedOn,
    string? Level,
    string Reason,
    bool IsOpened);