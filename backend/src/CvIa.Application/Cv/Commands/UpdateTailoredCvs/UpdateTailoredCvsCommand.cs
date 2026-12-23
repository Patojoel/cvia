using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.UpdateTailoredCvs;

/// <summary>UC-067 : reporter les changements du CV global dans les CV adaptés choisis (50 au plus), gratuitement et sans IA.</summary>
public sealed record UpdateTailoredCvsCommand(Guid UserId, IReadOnlyList<Guid> TailoredCvIds) : ICommand<UpdateTailoredCvsResponse>;