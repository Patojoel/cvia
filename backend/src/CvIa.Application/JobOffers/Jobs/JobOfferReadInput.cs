using System.Text.Json;

namespace CvIa.Application.JobOffers.Jobs;

/// <summary>
/// L'entrée de la tâche <c>offer.read</c> : l'offre à remplir et ce qu'il faut lire (texte, image, ou adresse normalisée d'un lien).
/// Effacée à la fin de la tâche (R9).
/// </summary>
public sealed record JobOfferReadInput(Guid OfferId, string? Text, byte[]? Image, string? ImageContentType, string? Url = null)
{
    /// <summary>UC-096 : l'adresse où postuler d'une offre trouvée par une recherche ; elle est gardée, jamais ouverte.</summary>
    public string? PageUrl { get; init; }

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}