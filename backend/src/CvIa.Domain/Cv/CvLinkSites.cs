using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>UC-108 R2, R5 : le site d'un lien, et les sites qu'une offre demande.</summary>
public static partial class CvLinkSites
{
    public const string Website = "website";
    public const string Portfolio = "portfolio";

    /// <summary>Au-delà, le texte n'est pas examiné : la détection ne doit jamais retarder ni faire échouer une lecture.</summary>
    public const int MaxExamined = 20_000;

    /// <summary>Par site cherché : un texte écrit pour ralentir la recherche ne trouve rien, il ne bloque personne.</summary>
    private static readonly TimeSpan MaxSearch = TimeSpan.FromMilliseconds(100);

    private static readonly (string Site, string[] Hosts, string Name)[] Known =
    [
        ("linkedin", ["linkedin.com"], @"linked ?in"),
        ("github", ["github.com"], @"git ?hub"),
        ("gitlab", ["gitlab.com"], @"git ?lab"),
        ("behance", ["behance.net"], "behance"),
        ("dribbble", ["dribbble.com"], "dribb?ble"),
        ("youtube", ["youtube.com", "youtu.be"], "you ?tube"),
        ("instagram", ["instagram.com"], "instagram"),
        ("facebook", ["facebook.com"], "facebook"),
        ("x", ["x.com", "twitter.com"], "twitter"),
        ("tiktok", ["tiktok.com"], "tik ?tok"),
    ];

    private static readonly (string Site, Regex Asked)[] Requests =
        [.. Known.Select(known => (known.Site, Request(known.Name))), (Portfolio, Request("porte?folio|book", loose: "porte?folio"))];

    /// <summary>L'hôte exact ou un sous-domaine : « github.com.exemple.cm » n'est pas GitHub.</summary>
    public static string Of(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return Website;
        }

        var host = uri.Host;
        return Known.FirstOrDefault(known => known.Hosts.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal))).Site ?? Website;
    }

    /// <summary>
    /// Les sites dont l'offre demande le profil, le compte ou le lien, dans l'ordre de la liste. Nommer un outil ne suffit pas (« GitLab CI »,
    /// « les pages Facebook de nos clients ») : le nom doit suivre « votre », « your », « profil », « lien » ou un verbe d'envoi, ou précéder
    /// « profile », « link » (« obligatoire », « apprécié » pour un portfolio).
    /// </summary>
    public static IReadOnlyList<string> AskedBy(string? text)
    {
        var plain = Plain(Examined(text));
        return Requests.Where(request => Matches(request.Asked, plain)).Select(request => request.Site).ToList();
    }

    public static IReadOnlyList<string> AskedByAnnouncement(string? raw)
    {
        try
        {
            var phrases = Sentences().Split(Plain(Examined(raw)));
            return AskedBy(string.Join('\n', phrases.Where(phrase => Demand().IsMatch(phrase) && !PageChrome().IsMatch(phrase))));
        }
        catch (RegexMatchTimeoutException)
        {
            return [];
        }
    }

    /// <summary>Les sites connus parmi ces valeurs, sans doublon, dans l'ordre de la liste.</summary>
    public static IReadOnlyList<string> Only(IEnumerable<string> sites)
    {
        var given = sites.ToHashSet(StringComparer.Ordinal);
        return Requests.Select(request => request.Site).Where(given.Contains).ToList();
    }

    /// <summary>Un lien répond à une demande de portfolio s'il est un site personnel, Behance ou Dribbble.</summary>
    public static bool Answers(string url, string asked)
    {
        var site = Of(url);
        return asked == Portfolio ? site is Website or "behance" or "dribbble" : site == asked;
    }

    /// <summary>UC-108 R6 : les demandes auxquelles aucun lien ne répond.</summary>
    public static IReadOnlyList<string> Missing(IReadOnlyList<string> asked, IReadOnlyList<CvLink> links) =>
        asked.Where(site => !links.Any(link => Answers(link.Url, site))).ToList();

    private static Regex Request(string name, string? loose = null)
    {
        // Entre la demande et le nom : des mots de liaison et d'autres sites (« vos profils GitHub et LinkedIn »), jamais une fin de phrase.
        const string Gap = @"[^\p{L}\p{N}.!?;\r\n]{1,12}";
        const string Link = "vers|to|de|d|du|un|une|a|an|the|le|la|les|votre|vos|your|profils?|profiles?|comptes?|accounts?|pages?|chaines?|"
            + "liens?|links?|url|et|and|ou|or|personnel|personal|linked ?in|git ?hub|git ?lab|behance|dribbble|you ?tube|porte?folio|book";
        var asking = "votre|vos|ton|ta|tes|your|profils?|profiles?|liens?(?: vers)?|links? to|"
            + "joindre|joignez|envoyer|envoyez|fournir|fournissez|partager|partagez|attach|include|send|share|submit|provide";
        // Pas un outil (« GitHub Actions ») ni les comptes de l'employeur ou de ses clients.
        const string NotAfter = @"(?!\s+(?:ci|actions|pages|copilot|ads|api|clients?|produits?)\b)(?!\s+de\s+(?:l'entreprise|la marque|la societe|nos|notre|clients?)\b)";
        var after = @"(?:profile|account|link|url)\b" + (loose is null ? "" : $"|(?<=(?:{loose})[ :]+)(?:requis|exige|apprecie|obligatoire|souhaite|required|welcomed?|appreciated)");
        return new Regex(
            $@"\b(?:{asking})(?:{Gap}(?:{Link})){{0,5}}{Gap}(?:{name})\b{NotAfter}|\b(?:{name})\b[ :]+(?:{after})",
            RegexOptions.CultureInvariant, MaxSearch);
    }

    private static string Examined(string? text) => text is null ? "" : text.Length > MaxExamined ? text[..MaxExamined] : text;

    private static bool Matches(Regex regex, string text)
    {
        try
        {
            return regex.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"(?:[.!?;](?=\s|$)|[|•·\r\n])+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Sentences();

    // Ce qui fait d'une phrase une demande : un envoi, une exigence ou une candidature.
    [GeneratedRegex(
        @"\b(?:joindre|joignez|envoyer|envoyez|envoi|fournir|fournissez|partagez|indiquer|indiquez|indiquant|preciser|precisez|ajoutez|merci|veuillez|"
            + @"please|attach|include|including|send|share|submit|provide|requis|exigee?s?|obligatoires?|appreciee?s?|souhaitee?s?|required|appreciated|"
            + @"welcomed?|a plus|un plus|candidatures?|applications?|postuler|postulez|apply|cv|resume)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Demand();

    // Les menus, pieds de page et boutons d'un site : suivre, partager, se connecter, postuler avec un compte, importer son profil.
    // « Envoyez votre CV avec votre profil LinkedIn » reste une demande ; « Postulez avec votre profil LinkedIn » est un bouton.
    [GeneratedRegex(
        @"\b(?:suivez|suivre|suis[ -]nous|follow(?: us|\s+@)|retrouvez[ -]nous|rejoignez[ -]nous (?:sur|on)|abonnez|subscribe|cookies?|connectez|connecter|connexion|"
            + @"sign[ -]?in|sign[ -]?up|log[ -]?in|register|inscri\w*|import\w*|creez votre|create your)\b"
            + @"|\b(?:partager|partagez|share|envoyer|envoyez|send)\s+(?:sur|on|to|via|par|cette|this|l'offre|the job)\b"
            + @"|(?<!\b(?:send|submit|attach|envoyer|envoyez|joindre|joignez|transmettre|transmettez)\b[^\r\n]{1,60}\b(?:cv|resume)\b[^\r\n]{0,20})"
            + @"\b(?:with|avec|via|using)\s+(?:(?:votre|your|mon|my)\s+)?(?:(?:profil|compte)\s+)?(?:linked ?in|facebook)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PageChrome();

    /// <summary>Minuscules sans accents, ponctuation gardée. Une moitié d'emoji (page coupée) devient un caractère neutre : Normalize la refuserait.</summary>
    private static string Plain(string text)
    {
        var wellFormed = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text));
        var plain = new StringBuilder(text.Length);
        foreach (var c in wellFormed.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(c == '’' ? '\'' : c);
            }
        }

        return plain.ToString();
    }
}