namespace CvIa.Api.Identity.Requests;

/// <summary>Retour de Google : une navigation du navigateur. Les refus deviennent une redirection vers le front, jamais un 400.</summary>
/// <param name="Code">Le code d'autorisation de Google.</param>
/// <param name="State">Le <c>state</c> envoyé au départ : doit être celui du cookie <c>cvia_google</c>.</param>
/// <param name="Error">Renseigné par Google quand le visiteur annule (<c>access_denied</c>).</param>
public sealed record GoogleCallbackRequest(string? Code, string? State, string? Error);