namespace CvIa.Application.Billing.Commands.AddCreditPack;

/// <summary>Le pack créé, hors vente (UC-077).</summary>
/// <param name="Id">Identifiant du pack.</param>
/// <param name="Version">La version des réglages du pays après l'ajout.</param>
public sealed record AddCreditPackResponse(Guid Id, int Version);