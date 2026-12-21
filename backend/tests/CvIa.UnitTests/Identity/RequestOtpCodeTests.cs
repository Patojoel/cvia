using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

public sealed class RequestOtpCodeTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid KnownDevice = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly RecordingOtpSender _sender = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly FakeIdentityHasher _hasher = new();
    private readonly InMemoryCountryRepository _countries = new(
        ACountry.Cameroon().Build(),
        ACountry.Cameroon().Inactive().WithCode("CI").Build());

    [Fact]
    public async Task S4_sends_a_six_digit_code_by_SMS_to_the_E164_number_and_answers_with_relative_durations()
    {
        var response = await Handle(Valid());

        var message = Assert.Single(_sender.Sent);
        Assert.Equal("+237612345678", message.Phone.Value);
        Assert.Equal(OtpChannel.Sms, message.Channel);
        Assert.Equal("123456", message.Code);
        Assert.Equal(new RequestOtpCodeResponse("sms", 300, 60, response.DeviceId, DeviceIsNew: true), response);
    }

    [Fact]
    public async Task The_stored_code_holds_only_hashes_and_the_context_of_the_request()
    {
        await Handle(Valid() with { Language = UiLanguage.En, DeviceId = KnownDevice });

        var stored = Assert.Single(_codes.Saved);
        var phone = PhoneNumber.FromE164("+237612345678");
        Assert.Equal(_hasher.Fingerprint(phone), stored.PhoneFingerprint);
        Assert.Equal(_hasher.HashCode(stored.PhoneFingerprint, "123456"), stored.CodeHash);
        Assert.Equal(new DeviceId(KnownDevice), stored.Device);
        Assert.Equal(new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.En, "2026-12-20"), stored.Context);
        Assert.Equal(Start.AddSeconds(300), stored.ExpiresAt);
    }

    [Fact]
    public async Task A_visitor_without_a_device_gets_a_new_one_and_a_known_device_is_kept()
    {
        var first = await Handle(Valid());
        _time.Advance(TimeSpan.FromSeconds(60));
        var second = await Handle(Valid() with { DeviceId = first.DeviceId });

        Assert.True(first.DeviceIsNew);
        Assert.False(second.DeviceIsNew);
        Assert.Equal(first.DeviceId, second.DeviceId);
        Assert.NotEqual(Guid.Empty, first.DeviceId);
    }

    [Fact]
    public async Task S13_the_message_is_in_the_language_chosen_by_the_visitor()
    {
        await Handle(Valid() with { Language = UiLanguage.En });

        Assert.Equal(UiLanguage.En, Assert.Single(_sender.Sent).Language);
    }

    [Fact]
    public async Task R10_the_answer_is_the_same_for_any_number_because_no_account_is_ever_looked_up()
    {
        var one = await Handle(Valid());
        var other = await Handle(Valid() with { NationalNumber = "699999999" });

        Assert.Equal(one with { DeviceId = default, DeviceIsNew = false }, other with { DeviceId = default, DeviceIsNew = false });
    }

    [Fact]
    public async Task S12_R11_when_the_sending_fails_nothing_is_kept_and_a_new_try_works_at_once()
    {
        _sender.FailWith = new OtpDeliveryFailed();

        var failure = await Assert.ThrowsAsync<OtpDeliveryFailed>(() => Handle(Valid()));
        _sender.FailWith = null;
        await Handle(Valid());

        Assert.Equal("OTP_DELIVERY_FAILED", failure.Code);
        Assert.Single(_codes.Saved);
        Assert.Single(_sender.Sent);
    }

    [Fact]
    public async Task S5_a_second_request_after_59_seconds_is_refused_and_sends_nothing()
    {
        await Handle(Valid());
        _time.Advance(TimeSpan.FromSeconds(59));

        var refusal = await Assert.ThrowsAsync<OtpResendTooEarly>(() => Handle(Valid()));

        Assert.Equal(1, refusal.RetryAfterSeconds);
        Assert.Single(_sender.Sent);
        Assert.Single(_codes.Saved);
    }

    [Fact]
    public async Task S6_a_second_request_after_60_seconds_sends_a_new_code()
    {
        await Handle(Valid());
        _time.Advance(TimeSpan.FromSeconds(60));

        await Handle(Valid());

        Assert.Equal(2, _sender.Sent.Count);
        Assert.Equal(2, _codes.Saved.Count);
    }

    [Fact]
    public async Task S10_a_device_that_already_got_ten_codes_in_the_hour_is_refused_for_an_eleventh_number()
    {
        for (var i = 0; i < 10; i++)
        {
            await Handle(Valid() with { NationalNumber = $"61234567{i}", DeviceId = KnownDevice });
        }

        var refusal = await Assert.ThrowsAsync<OtpTooManyRequests>(() =>
            Handle(Valid() with { NationalNumber = "699999999", DeviceId = KnownDevice }));

        Assert.Equal("OTP_TOO_MANY_REQUESTS", refusal.Code);
        Assert.Equal(10, _sender.Sent.Count);
    }

    [Fact]
    public async Task S1_R2_a_number_too_short_for_the_country_is_refused_and_sends_nothing()
    {
        await Assert.ThrowsAsync<PhoneNumberInvalid>(() => Handle(Valid() with { NationalNumber = "6123456" }));

        Assert.Empty(_sender.Sent);
        Assert.Empty(_codes.Saved);
    }

    [Theory]
    [InlineData("CI")]
    [InlineData("ZZ")]
    public async Task R1_an_inactive_or_unknown_country_is_refused(string countryCode)
    {
        await Assert.ThrowsAsync<CountryNotAvailable>(() => Handle(Valid() with { CountryCode = countryCode }));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task R9_a_channel_not_active_in_the_country_is_refused()
    {
        await Assert.ThrowsAsync<OtpChannelUnavailable>(() => Handle(Valid() with { Channel = OtpChannel.WhatsApp }));

        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2020-01-01")]
    public async Task S3_R3_without_the_current_terms_nothing_is_sent(string? termsVersion)
    {
        await Assert.ThrowsAsync<TermsNotAccepted>(() => Handle(Valid() with { TermsVersion = termsVersion }));

        Assert.Empty(_sender.Sent);
        Assert.Empty(_codes.Saved);
    }

    private static RequestOtpCodeCommand Valid() =>
        new("CM", "612345678", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", DeviceId: null);

    private Task<RequestOtpCodeResponse> Handle(RequestOtpCodeCommand command) =>
        new RequestOtpCodeHandler(
            _countries, _codes, _hasher, new FixedOneTimeCodeGenerator(), _sender, new SequentialIdGenerator(), _time,
            AnOtpPolicy.Default(), new ConsentPolicy("2026-12-20"))
            .Handle(command, TestContext.Current.CancellationToken);
}