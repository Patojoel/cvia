using CvIa.Application.Identity.Commands.AddPhoneNumber;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-012, second geste : saisir le code d'ajout ; le numéro devient celui du compte.</summary>
public sealed class AddPhoneNumberTests
{
    private const string PhoneText = "+237612345678";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Account = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid Device = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeIdentityHasher _hasher = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly SequentialIdGenerator _ids = new();

    public AddPhoneNumberTests() =>
        _users.Seed(User.Restore(Account, "CM", UiLanguage.Fr, phoneNumber: null, version: 0));

    [Fact]
    public async Task S4_R8_the_right_code_adds_the_number_and_announces_it_once()
    {
        var code = SendCode("123456", requestedBy: Account);
        _time.Advance(TimeSpan.FromSeconds(299));

        var response = await Handle("123456");

        Assert.Equal(new AddPhoneNumberResponse(Account, IsAdded: true), response);
        var saved = Assert.Single(_users.Saved);
        Assert.Equal(PhoneNumber.FromE164(PhoneText), saved.PhoneNumber);
        Assert.Equal("CM", saved.CountryCode);
        Assert.IsType<PhoneNumberVerified>(Assert.Single(_users.Events));
        Assert.Equal(VerificationOutcome.Confirmed, Assert.Single(_codes.VerificationsOf(code)).Outcome);
    }

    [Fact]
    public async Task S5_R4_an_expired_code_adds_nothing()
    {
        SendCode("123456", requestedBy: Account);
        _time.Advance(TimeSpan.FromSeconds(300));

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        AssertNothingAdded();
    }

    [Fact]
    public async Task R5_a_wrong_code_is_recorded_and_adds_nothing()
    {
        var code = SendCode("123456", requestedBy: Account);

        var refusal = await Assert.ThrowsAsync<OtpInvalid>(() => Handle("000000"));

        Assert.Equal(2, refusal.RemainingAttempts);
        Assert.Equal(VerificationOutcome.Rejected, Assert.Single(_codes.VerificationsOf(code)).Outcome);
        AssertNothingAdded();
    }

    [Fact]
    public async Task S7_R6_a_sign_in_code_adds_nothing_and_is_not_counted()
    {
        var code = SendCode("123456", requestedBy: null);

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        Assert.Empty(_codes.VerificationsOf(code));
        AssertNothingAdded();
    }

    [Fact]
    public async Task S8_R6_a_code_asked_by_another_account_adds_nothing()
    {
        SendCode("123456", requestedBy: Guid.CreateVersion7());

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        AssertNothingAdded();
    }

    [Fact]
    public async Task R4_a_number_without_any_code_is_refused_as_expired()
    {
        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        AssertNothingAdded();
    }

    [Fact]
    public async Task S9_R7_a_number_of_another_account_is_refused_after_the_right_code_and_both_accounts_stay_unchanged()
    {
        var owner = User.Restore(Guid.CreateVersion7(), "CM", UiLanguage.Fr, PhoneNumber.FromE164(PhoneText), version: 0);
        _users.Seed(owner);
        SendCode("123456", requestedBy: Account);

        await Assert.ThrowsAsync<PhoneNumberTaken>(() => Handle("123456"));

        Assert.Null(_users.Saved.Single(user => user.Id == Account).PhoneNumber);
        Assert.Equal(PhoneNumber.FromE164(PhoneText), _users.Saved.Single(user => user.Id == owner.Id).PhoneNumber);
        Assert.Empty(_users.Events);
    }

    [Fact]
    public async Task S9_R7_a_wrong_code_on_a_taken_number_says_the_code_is_wrong_and_reveals_nothing()
    {
        _users.Seed(User.Restore(Guid.CreateVersion7(), "CM", UiLanguage.Fr, PhoneNumber.FromE164(PhoneText), version: 0));
        SendCode("123456", requestedBy: Account);

        await Assert.ThrowsAsync<OtpInvalid>(() => Handle("000000"));
    }

    [Fact]
    public async Task S11_R12_the_same_entry_sent_again_succeeds_without_a_second_announcement()
    {
        SendCode("123456", requestedBy: Account);
        await Handle("123456");
        _time.Advance(TimeSpan.FromSeconds(40));

        var replay = await Handle("123456");

        Assert.Equal(new AddPhoneNumberResponse(Account, IsAdded: false), replay);
        Assert.Single(_users.Events);
    }

    [Fact]
    public async Task R1_an_account_that_has_another_number_is_refused()
    {
        var withNumber = User.Restore(Guid.CreateVersion7(), "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237699999999"), version: 0);
        _users.Seed(withNumber);
        SendCode("123456", requestedBy: withNumber.Id);

        await Assert.ThrowsAsync<PhoneNumberAlreadySet>(() => Handle("123456", withNumber.Id));

        Assert.Empty(_users.Events);
    }

    [Fact]
    public async Task Without_the_device_cookie_the_code_is_refused_as_expired()
    {
        SendCode("123456", requestedBy: Account);

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456", noDevice: true));

        AssertNothingAdded();
    }

    private void AssertNothingAdded()
    {
        Assert.Null(_users.Saved.Single(user => user.Id == Account).PhoneNumber);
        Assert.Empty(_users.Events);
    }

    private Guid SendCode(string code, Guid? requestedBy)
    {
        var fingerprint = _hasher.Fingerprint(PhoneNumber.FromE164(PhoneText));
        var sent = OneTimeCodeIssuance.Issue(
            OneTimeCodeHistory.Empty,
            AnOtpPolicy.Default(),
            Start,
            new NewOneTimeCode(
                _ids.NewId(), fingerprint, new DeviceId(Device), _hasher.HashCode(fingerprint, code),
                new OneTimeCodeContext(
                    "CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", requestedBy,
                    requestedBy is null ? OneTimeCodePurpose.SignIn : OneTimeCodePurpose.AddPhoneNumber)));
        _codes.Save(sent, CancellationToken.None);
        return sent.Id;
    }

    private Task<AddPhoneNumberResponse> Handle(string code, Guid? userId = null, bool noDevice = false) =>
        new AddPhoneNumberHandler(_codes, _users, _hasher, _ids, _time, AnOtpPolicy.Default())
            .Handle(new AddPhoneNumberCommand(userId ?? Account, PhoneText, code, noDevice ? null : Device), TestContext.Current.CancellationToken);
}