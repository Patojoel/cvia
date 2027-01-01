namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-119 R3 : l'adresse publique d'un site d'emploi, en <c>http</c> ou <c>https</c>, ports 80 et 443, sans identifiants, adresse IP ni
/// nom local. <see cref="Url"/> écrit le nom comme le réseau le lit (IDN).
/// <see cref="Key"/> la reconnaît sans <c>http(s)</c>, <c>www</c> ni <c>/</c> final. La garde contre un nom qui résout vers notre réseau
/// se fait à la connexion, quand le site sera lu.
/// </summary>
public sealed record SiteAddress(string Url, string Key)
{
    public const int MaxLength = 2_048;

    private static readonly string[] LocalSuffixes = [".local", ".localhost", ".internal", ".lan", ".home", ".home.arpa"];

    public static SiteAddress? TryParse(string? text)
    {
        var raw = text?.Trim();
        if (string.IsNullOrEmpty(raw)
            || raw.Length > MaxLength
            || raw.EnumerateRunes().Any(rune => System.Text.Rune.IsWhiteSpace(rune) || SourceText.IsHidden(rune))
            || !Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.UserInfo.Length > 0
            || uri.HostNameType != UriHostNameType.Dns
            || uri.Port is not (80 or 443)
            || IdnHostOf(uri) is not { } idn)
        {
            return null;
        }

        var host = idn.TrimEnd('.').ToLowerInvariant();
        if (!IsPublicName(host))
        {
            return null;
        }

        var name = host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
        var port = uri.IsDefaultPort ? "" : $":{uri.Port}";
        var url = $"{uri.Scheme}://{host}{port}{uri.PathAndQuery}{uri.Fragment}";
        return url.Length > MaxLength
            ? null
            : new SiteAddress(url, $"{name}{port}{uri.AbsolutePath.TrimEnd('/')}{uri.Query}");
    }

    // Un nom que les règles IDN ne savent pas écrire (caractère interdit, nom trop long) n'est pas une adresse.
    private static string? IdnHostOf(Uri uri)
    {
        try
        {
            return uri.IdnHost;
        }
        catch (UriFormatException)
        {
            return null;
        }
    }

    // Un nom public a un point et son dernier mot commence par une lettre : « 127.0.0.1. » ou « 0x7f.1 » n'en sont pas.
    private static bool IsPublicName(string host)
    {
        var dot = host.LastIndexOf('.');
        return dot > 0
            && dot < host.Length - 1
            && char.IsAsciiLetter(host[dot + 1])
            && !LocalSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.Ordinal));
    }
}