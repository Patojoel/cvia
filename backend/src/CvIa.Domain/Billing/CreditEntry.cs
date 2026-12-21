namespace CvIa.Domain.Billing;

/// <summary>Une ligne du grand livre, immuable. <paramref name="Amount"/> est signé ; <paramref name="ExpiresAt"/> est nul pour un crédit qui n'expire pas ;
/// <paramref name="SourceId"/> désigne ce qui l'a causé (le paiement d'un achat).</summary>
public sealed record CreditEntry(
    Guid Id, Guid UserId, CreditEntryKind Kind, int Amount, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, Guid? SourceId = null);