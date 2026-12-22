using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RewriteText;

/// <summary>UC-032 : demander une reformulation. Rien n'est écrit : l'appel à l'IA se fait hors transaction.</summary>
public sealed record RewriteTextCommand(Guid UserId, string Text, RewriteKind Kind, string Language) : ICommand<RewriteTextResponse>, ICommandInSteps;