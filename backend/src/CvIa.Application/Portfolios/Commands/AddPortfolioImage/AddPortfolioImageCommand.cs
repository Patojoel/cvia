using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.AddPortfolioImage;

/// <summary>
/// UC-101 : ajouter une image à un projet. L'id vient du front ; le même id envoyé deux fois n'ajoute rien. En étapes : l'image est refaite
/// sans connexion à la base ouverte.
/// </summary>
public sealed record AddPortfolioImageCommand(Guid UserId, Guid ProjectId, Guid ImageId, byte[] Content) : ICommand<AddPortfolioImageResponse>, ICommandInSteps;