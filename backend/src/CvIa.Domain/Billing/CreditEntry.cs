namespace CvIa.Domain.Billing;

/// <summary>Une ligne du grand livre, immuable. <paramref name="Amount"/> est signé ; <paramref name="ExpiresAt"/> est nul pour un crédit qui n'expire pas.</summary>
public sealed record CreditEntry(Guid Id, Guid UserId, CreditEntryKind Kind, int Amount, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt);