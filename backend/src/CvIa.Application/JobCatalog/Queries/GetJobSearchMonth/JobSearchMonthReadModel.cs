using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;

/// <summary>Les recherches du mois : les quatre parts font le total.</summary>
/// <param name="Total">Toutes les recherches.</param>
/// <param name="Ours">Servies par notre base seule.</param>
/// <param name="OursThenElsewhere">Notre base, puis le fournisseur.</param>
/// <param name="Elsewhere">Le fournisseur seul.</param>
/// <param name="Empty">Aucune offre, tout rendu.</param>
public sealed record MonthSearchesReadModel(int Total, int Ours, int OursThenElsewhere, int Elsewhere, int Empty);

/// <summary>L'IA d'un usage de la recherche.</summary>
/// <param name="Usage">`reading`, `trial`, `classify`, `search_ranking` ou `alert_ranking`.</param>
/// <param name="Calls">Les appels.</param>
/// <param name="CostUsdMicros">Le coût connu, en micro-dollars ; vide si aucun n'est connu.</param>
/// <param name="UnknownCalls">Les appels sans coût connu.</param>
public sealed record MonthAiUsageReadModel(string Usage, int Calls, long? CostUsdMicros, int UnknownCalls);

/// <summary>Les crédits débités par les recherches, les rendus déduits.</summary>
/// <param name="Purchased">Achetés.</param>
/// <param name="Offered">Offerts : ils ne rapportent rien.</param>
public sealed record MonthCreditsReadModel(int Purchased, int Offered);

/// <summary>Le mois de la recherche, sans aucun nom.</summary>
/// <param name="Month">Le mois, `2027-01`.</param>
/// <param name="Searches">Les recherches.</param>
/// <param name="Ai">Une ligne par usage qui a appelé l'IA.</param>
/// <param name="Apify">Vide pour un mois passé, ou si la période en cours n'a jamais été lue.</param>
/// <param name="Credits">La recette.</param>
/// <param name="WithoutResult">Les recherches sans résultat, 50 au plus.</param>
public sealed record JobSearchMonthReadModel(
    string Month,
    MonthSearchesReadModel Searches,
    IReadOnlyList<MonthAiUsageReadModel> Ai,
    ApifyBudgetReadModel? Apify,
    MonthCreditsReadModel Credits,
    IReadOnlyList<WithoutResult> WithoutResult);