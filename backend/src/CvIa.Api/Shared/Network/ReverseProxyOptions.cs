namespace CvIa.Api.Shared.Network;

/// <summary>
/// Section <c>ReverseProxy</c> : les proxys dont on croit l'en-tête <c>X-Forwarded-For</c>. Vides par défaut : l'en-tête est alors
/// ignoré, et le limiteur compte l'adresse de la connexion. À remplir avec les adresses de l'hébergeur au déploiement.
/// </summary>
public sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    /// <summary>Adresses IP des proxys de confiance (ex. <c>10.0.0.1</c>).</summary>
    public string[] KnownProxies { get; set; } = [];

    /// <summary>Réseaux de proxys de confiance en notation CIDR (ex. <c>10.1.0.0/16</c>).</summary>
    public string[] KnownNetworks { get; set; } = [];

    public bool IsEmpty => KnownProxies.Length == 0 && KnownNetworks.Length == 0;
}