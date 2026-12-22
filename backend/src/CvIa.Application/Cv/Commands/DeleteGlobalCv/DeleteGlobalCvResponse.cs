namespace CvIa.Application.Cv.Commands.DeleteGlobalCv;

/// <summary>Le CV global est supprimé ; le candidat peut en créer un autre.</summary>
public sealed record DeleteGlobalCvResponse(bool IsDeleted);