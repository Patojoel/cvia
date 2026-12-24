using CvIa.Application.Billing.Queries.HasPendingPayment;
using CvIa.Application.Identity.Commands.ChangeCountry;
using CvIa.Application.Identity.Commands.DeleteAccount;
using CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;
using CvIa.Application.Identity.Commands.LinkGoogle;
using CvIa.Application.Identity.Commands.PurgeDeletedAccount;
using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>
/// UC-010 demander la suppression, UC-011 purger, UC-013 lier Google, UC-007b changer de pays : les règles du compte, sur des fakes.
/// </summary>
public sealed class AccountLifecycleTests
{
    private const string PhoneText = "+237612345678";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid WithPhone = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid GoogleOnly = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a2");
    private static readonly Guid Device = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeIdentityHasher _hasher = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly RecordingOtpSender _sender = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly ConfigurableGoogleIdentityProvider _google = new();
    private readonly RecordingQueryDispatcher _queries = new() { Answer = _ => new PendingPaymentReadModel(false) };
    private readonly InMemoryCountryRepository _countries = new(
        ACountry.Cameroon().Build(), ACountry.Cameroon().WithCode("SN").Build(), ACountry.Cameroon().WithCode("CI").Inactive().Build());

    public AccountLifecycleTests()
    {
        _users.Seed(User.Restore(WithPhone, "CM", UiLanguage.En, PhoneNumber.FromE164(PhoneText), version: 0));
        _users.Seed(User.Restore(GoogleOnly, "CM", UiLanguage.Fr, null, version: 0, google: new GoogleLink("google-sub-1", Start)));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // --- UC-010 ---

    [Fact]
    public async Task UC010_R1_R3_the_deletion_code_goes_to_the_account_number_in_its_language_and_says_what_it_is_for()
    {
        await RequestDeletionCode(WithPhone);

        var message = Assert.Single(_sender.Sent);
        Assert.Equal(PhoneText, message.Phone.Value);
        Assert.Equal(UiLanguage.En, message.Language);
        Assert.Equal(OneTimeCodePurpose.DeleteAccount, message.Purpose);
        var stored = Assert.Single(_codes.Saved);
        Assert.Equal(WithPhone, stored.Context.RequestedBy);
        Assert.Equal(OneTimeCodePurpose.DeleteAccount, stored.Context.Purpose);
    }

    [Fact]
    public async Task UC010_R2_an_account_without_number_confirms_with_google_not_with_a_code()
    {
        await Assert.ThrowsAsync<DeletionRequiresGoogle>(() => RequestDeletionCode(GoogleOnly));
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task UC010_S1_R4_the_right_code_blocks_the_account_for_good_and_sets_the_purge_30_days_later()
    {
        await RequestDeletionCode(WithPhone);

        var response = await DeleteWithCode("123456");

        Assert.Equal(new DeleteAccountResponse(WithPhone, Start.AddDays(30)), response);
        Assert.Equal(new UserDeletion(Start, "sms"), Saved(WithPhone).Deletion);
        await Assert.ThrowsAsync<AccountDeletionPending>(() => DeleteWithCode("123456"));
    }

    [Fact]
    public async Task UC010_R3_a_wrong_code_deletes_nothing_and_a_sign_in_code_is_no_deletion_code()
    {
        await RequestDeletionCode(WithPhone);
        await Assert.ThrowsAsync<OtpInvalid>(() => DeleteWithCode("000000"));
        Assert.Null(Saved(WithPhone).Deletion);

        SendSignInCode("654321");
        await Assert.ThrowsAsync<OtpExpired>(() => DeleteWithCode("654321"));
        Assert.Null(Saved(WithPhone).Deletion);
    }

    [Fact]
    public async Task UC010_S2_a_google_account_confirms_with_its_own_google_account_only()
    {
        _google.Identity = new GoogleIdentity("google-sub-2", "other@gmail.com", EmailIsVerified: true);
        await Assert.ThrowsAsync<GoogleAccountMismatch>(() => DeleteWithGoogle(GoogleOnly));
        Assert.Null(Saved(GoogleOnly).Deletion);

        _google.Identity = new GoogleIdentity("google-sub-1", "awa@gmail.com", EmailIsVerified: true);
        var response = await DeleteWithGoogle(GoogleOnly);

        Assert.Equal(Start.AddDays(30), response.PurgeAfter);
        Assert.Equal(new UserDeletion(Start, "google"), Saved(GoogleOnly).Deletion);
    }

    [Fact]
    public void UC010_R5_an_account_being_deleted_cannot_sign_in_link_google_nor_change_country()
    {
        var user = User.Restore(WithPhone, "CM", UiLanguage.Fr, PhoneNumber.FromE164(PhoneText), 0, deletion: new UserDeletion(Start, "sms"));

        Assert.True(user.IsBeingDeleted);
        Assert.Throws<AccountDeletionPending>(user.EnsureNotBeingDeleted);
        Assert.Throws<AccountDeletionPending>(() => user.LinkGoogle(new GoogleIdentity("g", "a@b.c", true), Start));
        Assert.Throws<AccountDeletionPending>(() => user.ChangeCountry(ACountry.Cameroon().WithCode("SN").Build(), Guid.CreateVersion7(), Start));
    }

    // --- UC-011 ---

    [Fact]
    public async Task UC011_R1_R3_an_account_is_purged_30_days_after_the_request_not_before_and_only_once()
    {
        await RequestDeletionCode(WithPhone);
        await DeleteWithCode("123456");

        _time.Advance(TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1));
        Assert.False((await Purge(WithPhone)).IsPurged);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True((await Purge(WithPhone)).IsPurged);
        Assert.False((await Purge(WithPhone)).IsPurged);
        Assert.Equal([WithPhone], _users.Removed);
    }

    [Fact]
    public async Task UC071_R4_an_admin_account_loses_the_role_as_a_recorded_fact_when_it_is_erased()
    {
        var admin = Guid.Parse("0193d5a0-0000-7000-8000-0000000000ad");
        _users.Seed(User.Restore(
            admin, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237699999999"), version: 0,
            deletion: new UserDeletion(Start.AddDays(-31), "sms"), adminRole: new AdminRole(Start.AddDays(-60))));

        Assert.True((await Purge(admin)).IsPurged);

        Assert.Equal(new AdminRoleRevoked(admin, null, _time.GetUtcNow()), Assert.Single(_users.Events));
    }

    [Fact]
    public async Task UC011_an_account_never_deleted_is_never_purged()
    {
        _time.Advance(TimeSpan.FromDays(365));

        Assert.False((await Purge(GoogleOnly)).IsPurged);
        Assert.Empty(_users.Removed);
    }

    // --- UC-013 ---

    [Fact]
    public async Task UC013_S1_R1_a_phone_account_links_its_verified_google_account_once()
    {
        var first = await LinkGoogle(WithPhone, new GoogleIdentity("google-sub-9", "awa@gmail.com", true));
        var again = await LinkGoogle(WithPhone, new GoogleIdentity("google-sub-9", "awa@gmail.com", true));

        Assert.True(first.IsLinked);
        Assert.False(again.IsLinked);
        Assert.Equal("google-sub-9", Saved(WithPhone).Google?.GoogleId);
    }

    [Fact]
    public async Task UC013_R2_an_account_keeps_its_google_account()
    {
        await Assert.ThrowsAsync<GoogleAlreadyLinked>(() => LinkGoogle(GoogleOnly, new GoogleIdentity("google-sub-9", "x@gmail.com", true)));
    }

    [Fact]
    public async Task UC013_R3_a_google_account_of_another_account_is_refused_without_merging()
    {
        await Assert.ThrowsAsync<GoogleAccountTaken>(() => LinkGoogle(WithPhone, new GoogleIdentity("google-sub-1", "awa@gmail.com", true)));
        Assert.Null(Saved(WithPhone).Google);
    }

    [Fact]
    public async Task UC013_an_unverified_google_email_is_refused()
    {
        await Assert.ThrowsAsync<GoogleEmailNotVerified>(() => LinkGoogle(WithPhone, new GoogleIdentity("google-sub-9", "awa@gmail.com", false)));
    }

    // --- UC-007b ---

    [Fact]
    public async Task UC007b_S1_R5_the_country_changes_and_the_number_stays()
    {
        var response = await ChangeCountry(WithPhone, "SN");

        Assert.Equal(new ChangeCountryResponse(WithPhone, "SN", IsChanged: true), response);
        Assert.Equal("SN", Saved(WithPhone).CountryCode);
        Assert.Equal(PhoneNumber.FromE164(PhoneText), Saved(WithPhone).PhoneNumber);
        Assert.Equal(new CountryChange(_users.CountryChanges[0].Id, "CM", "SN", Start), Assert.Single(_users.CountryChanges));
    }

    [Fact]
    public async Task UC007b_R2_the_same_country_changes_nothing()
    {
        Assert.False((await ChangeCountry(WithPhone, "CM")).IsChanged);
        Assert.Empty(_users.CountryChanges);
    }

    [Fact]
    public async Task UC007b_R1_only_an_active_country_can_be_chosen()
    {
        await Assert.ThrowsAsync<CountryNotAvailable>(() => ChangeCountry(WithPhone, "CI"));
        await Assert.ThrowsAsync<CountryNotAvailable>(() => ChangeCountry(WithPhone, "ZZ"));
    }

    [Fact]
    public async Task UC007b_R3_no_change_while_a_payment_waits()
    {
        _queries.Answer = query => query is HasPendingPaymentQuery ? new PendingPaymentReadModel(true) : throw new InvalidOperationException();

        await Assert.ThrowsAsync<CountryChangeWhilePaymentPending>(() => ChangeCountry(WithPhone, "SN"));
        Assert.Equal("CM", Saved(WithPhone).CountryCode);
    }

    [Fact]
    public async Task UC007b_R4_one_change_every_30_days_at_most()
    {
        await ChangeCountry(WithPhone, "SN");
        _time.Advance(TimeSpan.FromDays(29));
        await Assert.ThrowsAsync<CountryChangeTooSoon>(() => ChangeCountry(WithPhone, "CM"));

        _time.Advance(TimeSpan.FromDays(1));
        Assert.True((await ChangeCountry(WithPhone, "CM")).IsChanged);
    }

    // --- Mise en place ---

    private UserSnapshot Saved(Guid userId) => _users.Saved.Single(user => user.Id == userId);

    private void SendSignInCode(string code)
    {
        var fingerprint = _hasher.Fingerprint(PhoneNumber.FromE164(PhoneText));
        _time.Advance(TimeSpan.FromMinutes(2));
        _codes.Save(
            OneTimeCodeIssuance.Issue(
                OneTimeCodeHistory.Empty,
                AnOtpPolicy.Default(),
                _time.GetUtcNow(),
                new NewOneTimeCode(_ids.NewId(), fingerprint, new DeviceId(Device), _hasher.HashCode(fingerprint, code),
                    new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20"))),
            CancellationToken.None);
    }

    private Task<RequestAccountDeletionCodeResponse> RequestDeletionCode(Guid userId) =>
        new RequestAccountDeletionCodeHandler(
            _users, _countries, _codes, _hasher, new FixedOneTimeCodeGenerator(), _sender, _ids, _time, AnOtpPolicy.Default(), new ConsentPolicy("2026-12-20"))
            .Handle(new RequestAccountDeletionCodeCommand(userId, OtpChannel.Sms, Device), Ct);

    private Task<DeleteAccountResponse> DeleteWithCode(string code) =>
        new DeleteAccountHandler(_codes, _users, _hasher, _ids, _time, AnOtpPolicy.Default())
            .Handle(new DeleteAccountCommand(WithPhone, code, Device), Ct);

    private Task<DeleteAccountWithGoogleResponse> DeleteWithGoogle(Guid userId) =>
        new DeleteAccountWithGoogleHandler(_google, _users, _time).Handle(new DeleteAccountWithGoogleCommand(userId, "code", "verifier"), Ct);

    private Task<PurgeDeletedAccountResponse> Purge(Guid userId) =>
        new PurgeDeletedAccountHandler(_users, _time).Handle(new PurgeDeletedAccountCommand(userId), Ct);

    private Task<LinkGoogleResponse> LinkGoogle(Guid userId, GoogleIdentity identity)
    {
        _google.Identity = identity;
        return new LinkGoogleHandler(_google, _users, _time).Handle(new LinkGoogleCommand(userId, "code", "verifier"), Ct);
    }

    private Task<ChangeCountryResponse> ChangeCountry(Guid userId, string country) =>
        new ChangeCountryHandler(_users, _countries, _queries, _ids, _time).Handle(new ChangeCountryCommand(userId, country), Ct);
}