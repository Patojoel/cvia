using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.SuggestJobChoices;

/// <summary>
/// UC-093 : les réponses proposées pour un métier, touché ou écrit. L'appel à l'IA se fait hors transaction ; les propositions s'écrivent
/// ensuite par <c>SaveJobChoices</c>.
/// </summary>
public sealed record SuggestJobChoicesCommand(Guid UserId, string Title, string Language) : ICommand<SuggestJobChoicesResponse>, ICommandInSteps;