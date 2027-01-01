using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.SpendCredits;

/// <summary>
/// UC-121 R5 : débiter tout de suite ce qui est donné tout de suite (<paramref name="SourceId"/>, ex. une recherche). Envoyée par la commande
/// d'un cas d'usage, jamais par une route.
/// </summary>
public sealed record SpendCreditsCommand(Guid UserId, Guid SourceId, int Credits) : ICommand<SpendCreditsResponse>;