using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Ports;

/// <summary>UC-082 R4 : le tarif d'un modèle en vigueur à une date ; <c>null</c> si aucun n'est connu.</summary>
public interface IAiModelPrices
{
    Task<AiModelPrice?> At(string model, DateTimeOffset at, CancellationToken cancellationToken);
}