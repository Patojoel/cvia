using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Changement de la langue du compte connecté. Le compte est celui du jeton : aucun identifiant n'est accepté.</summary>
public sealed record ChangeUiLanguageRequest
{
    /// <summary>Nouvelle langue de l'interface et des messages du compte : <c>fr</c> ou <c>en</c>.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string UiLanguage { get; init; }
}