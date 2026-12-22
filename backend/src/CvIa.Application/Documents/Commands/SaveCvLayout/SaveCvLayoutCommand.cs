using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Commands.SaveCvLayout;

/// <summary>UC-041, UC-045 : mémorise le modèle, le format et l'affichage de la photo. Gratuit.</summary>
public sealed record SaveCvLayoutCommand(Guid UserId, string Template, string Format, bool ShowPhoto) : ICommand<SaveCvLayoutResponse>;