using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.StartCvImport;

/// <summary>UC-034 : lire un ancien CV ; 3 crédits réservés.</summary>
public sealed record StartCvImportCommand(Guid UserId, string IdempotencyKey, byte[] Content) : ICommand<StartCvImportResponse>;