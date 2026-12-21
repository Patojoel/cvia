namespace CvIa.Application.Identity.Commands.ChangeUiLanguage;

/// <summary>Résultat du changement de langue.</summary>
/// <param name="UserId">Le compte modifié.</param>
/// <param name="UiLanguage">La langue du compte après l'appel (<c>fr</c> ou <c>en</c>).</param>
/// <param name="IsChanged"><c>true</c> si la langue a changé ; <c>false</c> si elle était déjà active (UC-007a R3).</param>
public sealed record ChangeUiLanguageResponse(Guid UserId, string UiLanguage, bool IsChanged);