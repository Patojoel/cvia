using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.SaveTailoringProgress;

/// <summary>
/// UC-069 R9 : une étape de l'adaptation est terminée (<see cref="Domain.Cv.TailoringSteps"/>). Le texte n'est pas gardé : lisible avant le
/// débit, il donnerait un CV gratuit à qui fait ensuite échouer la tâche.
/// </summary>
public sealed record SaveTailoringProgressCommand(Guid UserId, Guid TailoredCvId, string Step)
    : ICommand<SaveTailoringProgressResponse>;