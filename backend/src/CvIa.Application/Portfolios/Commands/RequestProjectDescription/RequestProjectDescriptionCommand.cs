using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.RequestProjectDescription;

/// <summary>UC-102 : faire écrire la description d'un projet à partir de ce que le candidat en dit (<paramref name="Notes"/>), pour 1 crédit.</summary>
public sealed record RequestProjectDescriptionCommand(
    Guid UserId, Guid DescriptionId, string Title, string Role, string Notes, string Language, string IdempotencyKey) : ICommand<RequestProjectDescriptionResponse>;