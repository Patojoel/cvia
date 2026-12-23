namespace CvIa.Domain.JobOffers;

/// <summary>
/// UC-053 : la fiche d'une offre, telle que lue puis corrigée par le candidat. Un champ non trouvé reste vide, jamais inventé (R1).
/// <see cref="ContractType"/> : un des <see cref="JobOfferSheetRules.ContractTypes"/>, ou vide. <see cref="Language"/> : <c>fr</c> ou <c>en</c>.
/// </summary>
public sealed record JobOfferSheet(
    string Title,
    string Company,
    string Location,
    string ContractType,
    IReadOnlyList<string> Missions,
    IReadOnlyList<string> Skills,
    string Education,
    string Experience,
    string Language,
    DateOnly? Deadline);