using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.DeleteTailoredCv;

/// <summary>UC-061 R2 : supprimer un CV adapté, définitivement, sans remboursement.</summary>
public sealed record DeleteTailoredCvCommand(Guid UserId, Guid TailoredCvId) : ICommand<DeleteTailoredCvResponse>;