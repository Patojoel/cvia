using System.Text.Json.Serialization;

namespace CvIa.Domain.JobOffers;

/// <summary>
/// UC-053 : la fiche d'une offre, telle que lue puis corrigée par le candidat. Un champ non trouvé reste vide, jamais inventé (R1).
/// <see cref="ContractType"/> : un des <see cref="JobOfferSheetRules.ContractTypes"/>, ou vide. <see cref="Language"/> : <c>fr</c> ou <c>en</c>.
/// <see cref="Contact"/> (UC-090) : gardé seulement s'il est écrit dans l'annonce, <c>null</c> sinon.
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
    DateOnly? Deadline,
    JobOfferContact? Contact = null)
{
    /// <summary>
    /// UC-108 R5 : les sites que le texte brut de l'annonce ou la fiche demandent, cherchés sans IA à l'écriture (<see cref="JobOffer.Fill"/>). Gardés dans le jsonb de la fiche par
    /// <c>JobOfferSheetJson</c> ; ignorés ailleurs : ni réponse HTTP, ni prompt, ni empreinte d'un score.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<string> AskedSites { get; init; } = [];
}