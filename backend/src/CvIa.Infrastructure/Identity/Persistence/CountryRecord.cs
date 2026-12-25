namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class CountryRecord
{
    public string Code { get; set; } = "";
    public string DialCode { get; set; } = "";
    public short NationalNumberLength { get; set; }
    public string[] OtpChannels { get; set; } = [];
    public string DefaultLanguage { get; set; } = "";
    public bool IsActive { get; set; }

    /// <summary>La version des réglages que l'admin modifie (la langue par défaut).</summary>
    public int Version { get; set; }
}