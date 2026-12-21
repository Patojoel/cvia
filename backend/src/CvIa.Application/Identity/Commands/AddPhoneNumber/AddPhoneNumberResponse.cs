namespace CvIa.Application.Identity.Commands.AddPhoneNumber;

/// <summary>Résultat de l'ajout du numéro.</summary>
/// <param name="UserId">Le compte modifié.</param>
/// <param name="IsAdded"><c>true</c> si le numéro vient d'être ajouté ; <c>false</c> pour un rejeu, le compte l'avait déjà (UC-012 R12).</param>
public sealed record AddPhoneNumberResponse(Guid UserId, bool IsAdded);