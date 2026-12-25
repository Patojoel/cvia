namespace CvIa.Api.Shared;

/// <summary>
/// Marque une route dont la réponse ne change jamais pour une même adresse (une image à id unique) : le navigateur la garde un jour, pour ne
/// pas la recharger sur un réseau lent. Tout le reste est <c>no-store</c>.
/// </summary>
internal sealed class BrowserCacheable
{
    public static readonly BrowserCacheable Instance = new();
}