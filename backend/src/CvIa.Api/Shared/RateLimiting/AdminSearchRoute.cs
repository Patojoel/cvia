namespace CvIa.Api.Shared.RateLimiting;

/// <summary>
/// UC-074 : marque la recherche de compte. Elle garde la limite de tout l'espace admin et reçoit en plus la sienne, contre
/// l'énumération de numéros ; une route n'a qu'une politique, la seconde limite est donc dans le limiteur global.
/// </summary>
internal sealed class AdminSearchRoute;