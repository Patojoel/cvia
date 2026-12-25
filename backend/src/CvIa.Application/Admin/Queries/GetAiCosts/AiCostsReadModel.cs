namespace CvIa.Application.Admin.Queries.GetAiCosts;

/// <summary>Le tableau des coûts IA ; aucun compte n'y est nommé.</summary>
/// <param name="Rows">Une ligne par valeur du regroupement, la plus chère d'abord.</param>
/// <param name="Totals">La période entière, sans clé.</param>
/// <param name="Revenue">Les paiements confirmés de la période, par devise.</param>
/// <param name="CostToRevenueRatio">Coût connu sur revenu (0,03 = 3 %) ; <c>null</c> sans revenu ou sans taux.</param>
public sealed record AiCostsReadModel(
    IReadOnlyList<AiCostRow> Rows, AiCostRow Totals, IReadOnlyList<RevenueRow> Revenue, decimal? CostToRevenueRatio);

/// <summary>Les appels d'un groupe.</summary>
/// <param name="Key">Action, modèle, version de prompt, pays ou langue ; <c>unknown</c> sans compte ; <c>null</c> pour le total.</param>
/// <param name="Calls">Appels au modèle.</param>
/// <param name="Actions">Actions distinctes : les appels d'une même tâche n'en font qu'une.</param>
/// <param name="ActionsWithKnownCost">Actions dont au moins un coût est connu : le diviseur du coût moyen.</param>
/// <param name="KnownCostUsdMicros">Somme des coûts connus, en micro-dollars.</param>
/// <param name="UnknownCostCalls">Appels sans coût connu, jamais comptés comme 0.</param>
/// <param name="FailedCalls">Appels qui n'ont pas réussi.</param>
public sealed record AiCostRow(
    string? Key, int Calls, int Actions, int ActionsWithKnownCost, long KnownCostUsdMicros, int UnknownCostCalls, int FailedCalls);

/// <summary>Le revenu d'une devise.</summary>
/// <param name="Currency">Code ISO 4217.</param>
/// <param name="AmountMinor">Somme encaissée, en unités mineures.</param>
/// <param name="MinorPerUsd">Unités mineures pour 1 USD ; <c>null</c> si le taux n'est pas réglé.</param>
public sealed record RevenueRow(string Currency, long AmountMinor, long? MinorPerUsd);