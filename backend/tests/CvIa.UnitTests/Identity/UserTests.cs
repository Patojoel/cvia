using CvIa.Domain.Identity;
using CvIa.Domain.Shared;

namespace CvIa.UnitTests.Identity;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly PhoneNumber Phone = PhoneNumber.FromE164("+237612345678");
    private static readonly PhoneNumberFingerprint Fingerprint = PhoneNumberFingerprint.FromBytes(new byte[32]);

    private static User Register(string? referralCode = null) => User.RegisterWithPhone(
        Id, Phone, Fingerprint, "CM", UiLanguage.En, Consent.Give("2026-12-20", "2026-12-20", Now), referralCode, Now);

    [Fact]
    public void R6_a_new_account_holds_the_number_the_country_the_language_and_the_consent()
    {
        var snapshot = Register("AWA123").ToSnapshot();

        Assert.Equal(Id, snapshot.Id);
        Assert.Equal(Phone, snapshot.PhoneNumber);
        Assert.Equal("CM", snapshot.CountryCode);
        Assert.Equal(UiLanguage.En, snapshot.Language);
        Assert.Equal(new UserRegistration("2026-12-20", Now, "AWA123"), snapshot.Registration);
    }

    [Fact]
    public void R7_a_new_account_without_a_referral_code_keeps_none()
    {
        Assert.Null(Register().ToSnapshot().Registration!.ReferralCode);
    }

    [Fact]
    public void R10_registration_records_UserRegistered_by_phone_and_PhoneNumberVerified_with_the_fingerprint_only()
    {
        var events = Register("AWA123").PullEvents();

        var registered = Assert.Single(events.OfType<UserRegistered>());
        Assert.Equal(new UserRegistered(Id, "CM", "en", "phone", "AWA123", Now), registered);
        var verified = Assert.Single(events.OfType<PhoneNumberVerified>());
        Assert.Equal(new PhoneNumberVerified(Id, Convert.ToBase64String(new byte[32]), Now), verified);
        Assert.Equal(2, events.Count);
    }

    [Fact]
    public void The_events_are_integration_events_with_stable_types()
    {
        var events = Register().PullEvents().Cast<IIntegrationEvent>().Select(e => e.Type).Order().ToArray();

        Assert.Equal(["identity.phone_number_verified", "identity.user_registered"], events);
    }

    [Fact]
    public void R9_a_restored_account_records_no_event_and_is_not_new()
    {
        var restored = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        Assert.Empty(restored.PullEvents());
        Assert.False(restored.IsNew);
        Assert.Equal(UiLanguage.Fr, restored.Language);
    }
}