namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class CountryRecord
{
    public string Code { get; set; } = "";
    public string DialCode { get; set; } = "";
    public short NationalNumberLength { get; set; }
    public string[] OtpChannels { get; set; } = [];
    public string DefaultLanguage { get; set; } = "";
    public bool IsActive { get; set; }
}