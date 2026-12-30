namespace CvIa.Application.Billing.Queries.GetMyCredits;

/// <summary>Le solde et les derniers mouvements, du plus récent au plus ancien (UC-021 R9).</summary>
/// <param name="Balance">Les crédits disponibles ; 0 pour un compte sans mouvement.</param>
/// <param name="Offered">La part offerte du solde, dépensée en premier et qui peut expirer (UC-024).</param>
/// <param name="Entries">Les 50 derniers mouvements.</param>
/// <param name="PendingWelcomeBonus">
/// Les crédits de bienvenue que ce compte recevra en vérifiant un numéro jamais crédité (R12) ; 0 s'il a déjà un numéro.
/// </param>
public sealed record MyCreditsReadModel(int Balance, int Offered, IReadOnlyList<CreditEntryReadModel> Entries, int PendingWelcomeBonus);

/// <summary>Un mouvement de crédits.</summary>
/// <param name="Id">Identifiant du mouvement.</param>
/// <param name="Kind">
/// Sa nature : <c>welcome_bonus</c>, <c>referral_bonus</c>, <c>purchase</c>, <c>expiry</c>, <c>debit</c>, <c>refund</c> ou
/// <c>adjustment</c> (correction par le support).
/// </param>
/// <param name="Amount">Le nombre de crédits, signé.</param>
/// <param name="CreatedAt">La date du mouvement.</param>
/// <param name="ExpiresAt">L'échéance des crédits offerts, ou null s'ils n'expirent pas.</param>
public sealed record CreditEntryReadModel(Guid Id, string Kind, int Amount, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt);