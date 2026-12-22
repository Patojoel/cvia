using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-012, premier geste : demander le code d'ajout d'un numéro depuis un compte Google.</summary>
public sealed class RequestPhoneNumberCodeTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Account = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid KnownDevice = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly RecordingOtpSender _sender = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly FakeIdentityHasher _hasher = new();
    private readonly InMemoryCountryRepository _countries = new(ACountry.Cameroon().Build());

    public RequestPhoneNumberCodeTests() =>
        _users.Seed(User.Restore(Account, "CM", UiLanguage.En, phoneNumber: null, version: 0));

    [Fact]
    public async Task R9_S10_the_code_goes_to_the_E164_number_in_the_language_of_the_account()
    {
        var response = await Handle(Valid());

        var message = Assert.Single(_sender.Sent);
        Assert.Equal("+237612345678", message.Phone.Value);
        Assert.Equal(UiLanguage.En, message.Language);
        Assert.Equal("123456", message.Code);
        Assert.Equal(new RequestPhoneNumberCodeResponse("sms", 300, 60, KnownDevice, DeviceIsNew: false), response);
    }

    [Fact]
    public async Task R6_the_stored_code_is_an_add_code_of_this_account()
    {
        await Handle(Valid());

        var stored = Assert.Single(_codes.Saved);
        Assert.Equal(new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.En, "2026-12-20", RequestedBy: Account, OneTimeCodePurpose.AddPhoneNumber), stored.Context);
        Assert.Equal(_hasher.HashCode(stored.PhoneFingerprint, "123456"), stored.CodeHash);
    }

    [Fact]
    public async Task An_account_without_a_device_gets_a_new_one()
    {
        var response = await Handle(Valid() with { DeviceId = null });

        Assert.True(response.DeviceIsNew);
        Assert.NotEqual(Guid.Empty, response.DeviceId);
    }

    [Fact]
    public async Task S1_R1_an_account_that_has_a_number_gets_no_code()
    {
        var withNumber = Guid.CreateVersion7();
        _users.Seed(User.Restore(withNumber, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237699999999"), version: 0));

        await Assert.ThrowsAsync<PhoneNumberAlreadySet>(() => Handle(Valid() with { UserId = withNumber }));

        Assert.Empty(_sender.Sent);
        Assert.Empty(_codes.Saved);
    }

    [Fact]
    public async Task S2_R2_an_invalid_number_gets_no_code()
    {
        await Assert.ThrowsAsync<PhoneNumberInvalid>(() => Handle(Valid() with { NationalNumber = "6123456" }));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task S3_R3_a_new_code_waits_60_seconds_after_the_previous_one()
    {
        await Handle(Valid());
        _time.Advance(TimeSpan.FromSeconds(59));

        var refusal = await Assert.ThrowsAsync<OtpResendTooEarly>(() => Handle(Valid()));

        Assert.Equal(1, refusal.RetryAfterSeconds);
        Assert.Single(_sender.Sent);
    }

    [Fact]
    public async Task R11_a_failed_delivery_keeps_nothing()
    {
        _sender.FailWith = new OtpDeliveryFailed();

        await Assert.ThrowsAsync<OtpDeliveryFailed>(() => Handle(Valid()));

        Assert.Empty(_codes.Saved);
    }

    [Fact]
    public async Task A_deleted_account_gets_no_code()
    {
        await Assert.ThrowsAsync<UserNotFound>(() => Handle(Valid() with { UserId = Guid.CreateVersion7() }));

        Assert.Empty(_sender.Sent);
    }

    private static RequestPhoneNumberCodeCommand Valid() =>
        new(Account, "CM", "612345678", OtpChannel.Sms, KnownDevice);

    private Task<RequestPhoneNumberCodeResponse> Handle(RequestPhoneNumberCodeCommand command) =>
        new RequestPhoneNumberCodeHandler(
            _users, _countries, _codes, _hasher, new FixedOneTimeCodeGenerator(), _sender, new SequentialIdGenerator(), _time,
            AnOtpPolicy.Default(), new ConsentPolicy("2026-12-20"))
            .Handle(command, TestContext.Current.CancellationToken);
}