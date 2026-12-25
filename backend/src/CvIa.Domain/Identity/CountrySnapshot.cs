namespace CvIa.Domain.Identity;

public sealed record CountrySnapshot(
    string Code,
    string DialCode,
    int NationalNumberLength,
    IReadOnlyList<OtpChannel> OtpChannels,
    UiLanguage DefaultLanguage,
    bool IsActive,
    int Version = 0);