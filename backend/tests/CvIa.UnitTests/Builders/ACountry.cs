using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Builders;

internal sealed class ACountry
{
    private CountrySnapshot _snapshot = new("CM", "237", 9, [OtpChannel.Sms], UiLanguage.Fr, IsActive: true);

    public static ACountry Cameroon() => new();

    public ACountry Inactive() { _snapshot = _snapshot with { IsActive = false }; return this; }

    public ACountry WithChannels(params OtpChannel[] channels) { _snapshot = _snapshot with { OtpChannels = channels }; return this; }

    public ACountry WithCode(string code) { _snapshot = _snapshot with { Code = code }; return this; }

    public Country Build() => Country.Restore(_snapshot);
}