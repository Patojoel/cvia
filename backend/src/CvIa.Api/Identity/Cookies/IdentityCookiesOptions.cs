namespace CvIa.Api.Identity.Cookies;

/// <summary>Section <c>Identity:Cookies</c>. <c>Secure</c> ne peut valoir <c>false</c> qu'hors Production (test sur téléphone en http).</summary>
public sealed class IdentityCookiesOptions
{
    public const string SectionName = "Identity:Cookies";

    public bool Secure { get; set; } = true;
}