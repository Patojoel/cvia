namespace CvIa.Application.Billing.Commands.AdjustCredits;

/// <summary>Le solde après la correction (UC-076).</summary>
/// <param name="EntryId">Le mouvement ajouté au grand livre.</param>
/// <param name="Available">Crédits disponibles.</param>
/// <param name="Offered">Dont crédits offerts.</param>
public sealed record AdjustCreditsResponse(Guid EntryId, int Available, int Offered);