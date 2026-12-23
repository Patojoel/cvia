namespace CvIa.Application.Cv.Commands.UpdateTailoredCvs;

/// <summary>Le nombre de CV adaptés mis à jour (ceux qui étaient déjà à jour ne comptent pas).</summary>
public sealed record UpdateTailoredCvsResponse(int Updated);