namespace CvIa.Application.Documents.Commands.SaveCvLayout;

/// <summary>Le choix enregistré.</summary>
public sealed record SaveCvLayoutResponse(string Template, string Format, bool ShowPhoto);