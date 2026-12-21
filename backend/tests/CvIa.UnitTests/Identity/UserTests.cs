using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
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
        Assert.Equal(new PhoneNumberVerified(Id, Convert.ToBase64String(new byte[32]), "CM", Now), verified);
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

    // --- UC-004 : compte créé par Google ---

    private static User RegisterGoogle(string email = "Awa@Gmail.com", bool verified = true, string? referralCode = null) =>
        User.RegisterWithGoogle(
            Id, new GoogleIdentity("google-sub-1", email, verified), "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Now), referralCode, Now);

    [Fact]
    public void UC004_R7_a_google_account_has_no_number_and_a_verified_lowercase_email_linked_to_its_google_id()
    {
        var snapshot = RegisterGoogle().ToSnapshot();

        Assert.Null(snapshot.PhoneNumber);
        Assert.Equal(new UserEmail("awa@gmail.com", Now), snapshot.Email);
        Assert.Equal(new GoogleLink("google-sub-1", Now), snapshot.Google);
        Assert.Equal(("CM", UiLanguage.Fr), (snapshot.CountryCode, snapshot.Language));
        Assert.Equal(new UserRegistration("2026-12-20", Now, null), snapshot.Registration);
    }

    [Fact]
    public void UC004_R7_an_email_that_google_did_not_verify_refuses_the_account()
    {
        var refusal = Assert.Throws<GoogleEmailNotVerified>(() => RegisterGoogle(verified: false));

        Assert.Equal("GOOGLE_EMAIL_NOT_VERIFIED", refusal.Code);
    }

    [Fact]
    public void UC004_R8_the_referral_code_is_only_kept()
    {
        Assert.Equal("AWA123", RegisterGoogle(referralCode: "AWA123").ToSnapshot().Registration!.ReferralCode);
    }

    [Fact]
    public void UC004_R9_a_google_account_records_UserRegistered_by_google_and_never_PhoneNumberVerified()
    {
        var events = RegisterGoogle(referralCode: "AWA123").PullEvents();

        var registered = Assert.IsType<UserRegistered>(Assert.Single(events));
        Assert.Equal(new UserRegistered(Id, "CM", "fr", "google", "AWA123", Now), registered);
    }

    [Fact]
    public void UC004_R7_a_phone_account_has_no_email_and_no_google_link()
    {
        var snapshot = Register().ToSnapshot();

        Assert.Null(snapshot.Email);
        Assert.Null(snapshot.Google);
    }

    // --- UC-007a : changer la langue du compte ---

    [Fact]
    public void UC007a_R5_changing_the_language_makes_it_the_language_of_the_account_and_says_so()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        var isChanged = user.ChangeUiLanguage(UiLanguage.En);

        Assert.True(isChanged);
        Assert.Equal(UiLanguage.En, user.Language);
        Assert.Equal(UiLanguage.En, user.ToSnapshot().Language);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC007a_R3_choosing_the_active_language_changes_nothing()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        var isChanged = user.ChangeUiLanguage(UiLanguage.Fr);

        Assert.False(isChanged);
        Assert.Equal(UiLanguage.Fr, user.Language);
        Assert.Empty(user.PullEvents());
    }

    // --- UC-012 : ajouter un numéro à un compte Google ---

    private static User AGoogleAccount() => User.Restore(Id, "CM", UiLanguage.Fr, phoneNumber: null, version: 3);

    [Fact]
    public void UC012_R1_an_account_that_has_a_number_cannot_ask_to_add_one()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        Assert.Throws<PhoneNumberAlreadySet>(user.EnsureCanAddPhoneNumber);
    }

    [Fact]
    public void UC012_R1_an_account_without_a_number_may_ask_to_add_one()
    {
        AGoogleAccount().EnsureCanAddPhoneNumber();
    }

    [Fact]
    public void UC012_R8_adding_a_number_keeps_it_and_records_PhoneNumberVerified_with_the_fingerprint_only()
    {
        var user = AGoogleAccount();

        var isAdded = user.AddVerifiedPhoneNumber(Phone, Fingerprint, Now);

        Assert.True(isAdded);
        Assert.Equal(Phone, user.ToSnapshot().PhoneNumber);
        Assert.Equal("CM", user.ToSnapshot().CountryCode);
        var verified = Assert.Single(user.PullEvents());
        Assert.Equal(new PhoneNumberVerified(Id, Convert.ToBase64String(new byte[32]), "CM", Now), verified);
    }

    [Fact]
    public void UC012_R12_adding_the_same_number_again_changes_nothing_and_records_nothing()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 4);

        var isAdded = user.AddVerifiedPhoneNumber(Phone, Fingerprint, Now);

        Assert.False(isAdded);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC012_R1_adding_another_number_to_an_account_that_has_one_is_refused()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 4);

        Assert.Throws<PhoneNumberAlreadySet>(() =>
            user.AddVerifiedPhoneNumber(PhoneNumber.FromE164("+237699999999"), Fingerprint, Now));
        Assert.Empty(user.PullEvents());
    }
}