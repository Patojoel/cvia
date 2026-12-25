namespace CvIa.Domain.Billing;

/// <summary>Un pack de crédits d'un pays (UC-077). Il ne se supprime jamais : il est retiré de la vente (UC-079 R1).</summary>
public sealed record CreditPack(Guid Id, string NameFr, string NameEn, int Credits, long PriceMinor, short Position, bool IsOnSale);