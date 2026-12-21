namespace CvIa.Application.Billing.Queries.GetMyCreditPacks;

/// <summary>Les packs d'un pays, dans l'ordre fixé pour ce pays (UC-022 R4).</summary>
/// <param name="Currency">La devise des prix (ISO 4217, ex. XAF), ou null si le pays n'a aucun réglage.</param>
/// <param name="Packs">Les packs ; vide si la recharge n'est pas ouverte dans le pays (R6).</param>
public sealed record CreditPacksReadModel(string? Currency, IReadOnlyList<CreditPackReadModel> Packs)
{
    /// <summary>Pays sans pack : jamais 404 (R6).</summary>
    public static readonly CreditPacksReadModel None = new(null, []);
}

/// <summary>Un pack de crédits.</summary>
/// <param name="Id">Identifiant du pack.</param>
/// <param name="Code">Code stable, traduit par le front (ex. <c>standard</c>).</param>
/// <param name="Credits">Le nombre de crédits du pack.</param>
/// <param name="PriceMinor">Le prix dans la plus petite unité de la devise (XAF : sans décimales, 2 500 FCFA = 2500).</param>
/// <param name="IsFeatured">Vrai pour le pack « le plus choisi » (au plus un par pays, R3).</param>
public sealed record CreditPackReadModel(Guid Id, string Code, int Credits, long PriceMinor, bool IsFeatured);