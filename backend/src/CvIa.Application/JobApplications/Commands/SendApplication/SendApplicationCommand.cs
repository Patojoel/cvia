using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.SendApplication;

/// <summary>
/// UC-090 : postuler. Les ids de la candidature et de l'envoi viennent du front ; le même envoi renvoyé rend la même réponse, sans
/// second e-mail. Sans <paramref name="TailoredCvId"/> : le CV global.
/// </summary>
public sealed record SendApplicationCommand(
    Guid UserId, Guid ApplicationId, Guid SendId, Guid OfferId, Guid? TailoredCvId, ApplicationContent Content, bool WithLetter)
    : ICommand<ApplicationSentResponse>, ICommandInSteps;