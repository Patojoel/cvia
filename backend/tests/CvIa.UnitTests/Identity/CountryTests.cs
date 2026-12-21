using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Identity;

public sealed class CountryTests
{
    [Fact]
    public void R1_a_country_switched_off_is_not_available()
    {
        var country = ACountry.Cameroon().Inactive().Build();

        var refusal = Assert.Throws<CountryNotAvailable>(country.EnsureAvailable);

        Assert.Equal("COUNTRY_NOT_AVAILABLE", refusal.Code);
    }

    [Fact]
    public void R1_an_active_country_is_available() => ACountry.Cameroon().Build().EnsureAvailable();

    [Theory]
    [InlineData("61234567")]      // 8 chiffres : trop court
    [InlineData("6123456789")]    // 10 chiffres : trop long
    [InlineData("61234567a")]     // une lettre
    [InlineData("612 345 678")]   // des espaces
    [InlineData("+23761234567")]  // déjà préfixé
    [InlineData("")]
    public void R2_a_number_that_does_not_fit_the_country_is_refused(string national)
    {
        var country = ACountry.Cameroon().Build();

        Assert.Throws<PhoneNumberInvalid>(() => country.ParsePhoneNumber(national));
    }

    [Fact]
    public void R2_a_valid_national_number_becomes_an_E164_number_with_the_dial_code()
    {
        var phone = ACountry.Cameroon().Build().ParsePhoneNumber("612345678");

        Assert.Equal("+237612345678", phone.Value);
    }

    [Fact]
    public void R9_a_channel_that_is_not_active_in_the_country_is_refused()
    {
        var country = ACountry.Cameroon().WithChannels(OtpChannel.Sms).Build();

        var refusal = Assert.Throws<OtpChannelUnavailable>(() => country.EnsureChannel(OtpChannel.WhatsApp));

        Assert.Equal("OTP_CHANNEL_UNAVAILABLE", refusal.Code);
    }

    [Fact]
    public void R9_an_active_channel_is_accepted()
    {
        var country = ACountry.Cameroon().WithChannels(OtpChannel.Sms, OtpChannel.WhatsApp).Build();

        country.EnsureChannel(OtpChannel.WhatsApp);
    }
}