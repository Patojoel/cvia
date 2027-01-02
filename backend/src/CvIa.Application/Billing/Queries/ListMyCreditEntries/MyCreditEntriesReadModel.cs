using CvIa.Application.Billing.Queries.GetMyCredits;

namespace CvIa.Application.Billing.Queries.ListMyCreditEntries;

/// <summary>Une page de l'historique des crédits, du plus récent au plus ancien.</summary>
/// <param name="Entries">Les mouvements de la page.</param>
/// <param name="Page">La page lue : la dernière si celle demandée n'existe pas.</param>
/// <param name="Total">Le nombre de mouvements du compte.</param>
public sealed record MyCreditEntriesReadModel(IReadOnlyList<CreditEntryReadModel> Entries, int Page, int Total);