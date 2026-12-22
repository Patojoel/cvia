namespace CvIa.Application.Documents.Commands.ForgetCvLayout;

/// <summary>Faux si aucun choix n'était mémorisé : un message rejoué ne refuse rien.</summary>
public sealed record ForgetCvLayoutResponse(bool IsForgotten);