using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>
/// UC-111 R4 : un budget d'envois par pays sur 24 heures glissantes, dont les demandes ordinaires n'atteignent que 70 %. Le reste
/// va aux téléphones déjà confirmés et à la suppression d'un compte. Ici le budget est de 10.
/// </summary>
public sealed class OtpSendBudgetTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Account = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid Phone = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly RecordingOtpSender _sender = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly RecordingOtpBudgetAlerts _alerts = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly InMemoryCountryRepository _countries = new(
        ACountry.Cameroon().Build(),
        ACountry.Cameroon().WithCode("CI").Build());

    [Fact]
    public async Task R4_ordinary_requests_stop_at_seven_tenths_of_the_budget()
    {
        await Ask("612345601");
        _time.Advance(TimeSpan.FromHours(1));
        await AskOthers(6);

        var refusal = await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345699"));

        // Le premier envoi sort de la fenêtre dans 23 heures.
        Assert.Equal(("OTP_DAILY_BUDGET_REACHED", 82800), (refusal.Code, refusal.RetryAfterSeconds));
        Assert.Equal(7, _sender.Sent.Count);
        Assert.Equal(7, _codes.Saved.Count);
    }

    [Fact]
    public async Task R4_a_phone_that_already_confirmed_its_number_passes_beyond_seven_tenths()
    {
        await AskAndConfirm("612345601", Phone);
        await AskOthers(6);
        _time.Advance(TimeSpan.FromMinutes(1));

        await Ask("612345601", device: Phone);

        Assert.Equal(8, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_the_number_of_a_registered_account_from_an_unknown_phone_gets_the_same_refusal()
    {
        _users.Seed(User.Restore(Account, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237612345601"), version: 0));
        await AskAndConfirm("612345601", Phone);
        await AskOthers(6);
        _time.Advance(TimeSpan.FromMinutes(1));

        var registered = await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345601"));
        var unknown = await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345699"));

        Assert.Equal((unknown.Code, unknown.RetryAfterSeconds), (registered.Code, registered.RetryAfterSeconds));
    }

    [Fact]
    public async Task R4_nobody_passes_once_the_whole_budget_is_used()
    {
        await AskAndConfirm("612345601", Phone);
        await AskOthers(6);
        SeedDeletingAccount();
        await DeleteCode();
        _time.Advance(TimeSpan.FromMinutes(1));
        await Ask("612345601", device: Phone);
        _time.Advance(TimeSpan.FromMinutes(1));
        await Ask("612345601", device: Phone);

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(async () =>
        {
            _time.Advance(TimeSpan.FromMinutes(1));
            await Ask("612345601", device: Phone);
        });
        Assert.Equal(10, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_the_code_that_deletes_an_account_passes_beyond_seven_tenths()
    {
        await AskOthers(7);
        SeedDeletingAccount();

        await DeleteCode();

        Assert.Equal(8, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_a_code_to_add_a_number_stops_where_ordinary_requests_stop()
    {
        _users.Seed(User.Restore(Account, "CM", UiLanguage.Fr, phoneNumber: null, version: 0));
        await AskOthers(7);

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Requests().Handle(
            new RequestPhoneNumberCodeCommand(Account, "CM", "612345699", OtpChannel.Sms, DeviceId: null)));
    }

    [Fact]
    public async Task R4_half_of_the_budget_is_a_warning_and_only_the_whole_budget_is_an_alarm()
    {
        await AskOthers(5);
        Assert.Empty(_alerts.HalfUsed);

        await Ask("612345698");

        Assert.Equal(["CM"], _alerts.HalfUsed);
        await Ask("612345697");
        await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345696"));
        Assert.Empty(_alerts.Countries);
    }

    [Fact]
    public async Task R4_a_refusal_of_the_whole_budget_raises_the_alarm()
    {
        await AskOthers(7);
        SeedDeletingAccount();
        for (var i = 0; i < 3; i++)
        {
            _time.Advance(TimeSpan.FromMinutes(1));
            await DeleteCode();
        }

        _time.Advance(TimeSpan.FromMinutes(1));
        await Assert.ThrowsAsync<OtpDailyBudgetReached>(DeleteCode);

        Assert.Equal(["CM"], _alerts.Countries);
    }

    [Fact]
    public async Task R4_a_send_of_24_hours_ago_no_longer_counts()
    {
        await AskOthers(7);
        _time.Advance(TimeSpan.FromHours(24));

        await Ask("612345699");

        Assert.Equal(8, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_the_budget_of_a_country_does_not_stop_another_one()
    {
        await AskOthers(7);

        await Ask("612345699", "CI");

        Assert.Equal(8, _sender.Sent.Count);
    }

    [Fact]
    public async Task R3_a_send_that_certainly_failed_does_not_use_the_budget()
    {
        _sender.FailWith = new OtpDeliveryFailed();
        for (var i = 0; i < 8; i++)
        {
            await Assert.ThrowsAsync<OtpDeliveryFailed>(() => Ask($"61234560{i}"));
        }

        _sender.FailWith = null;
        await Ask("612345699");

        Assert.Single(_codes.Saved);
    }

    [Fact]
    public async Task R4_a_refusal_of_the_number_itself_is_answered_before_the_budget()
    {
        await AskOthers(7);

        await Assert.ThrowsAsync<OtpResendTooEarly>(() => Ask("612345600"));
    }

    [Fact]
    public async Task UC111_a_number_gets_twenty_codes_a_day_from_phones_that_never_confirmed_it()
    {
        await TwentyCodesFromUnknownPhones("612345601");

        var refusal = await Assert.ThrowsAsync<OtpTooManyRequests>(() => Unlimited("612345601"));

        // 20 codes espacés de 70 minutes : le premier sort de la fenêtre dans 40 minutes.
        Assert.Equal(("OTP_TOO_MANY_REQUESTS", 2400), (refusal.Code, refusal.RetryAfterSeconds));
    }

    [Fact]
    public async Task UC111_the_daily_limit_of_a_number_never_stops_the_phone_that_confirmed_it()
    {
        await AskAndConfirm("612345601", Phone);
        _time.Advance(TimeSpan.FromMinutes(70));
        await TwentyCodesFromUnknownPhones("612345601");

        await Unlimited("612345601", Phone);

        Assert.Equal(22, _sender.Sent.Count);
    }

    [Fact]
    public async Task UC111_the_codes_of_a_confirmed_phone_do_not_fill_the_daily_limit_of_its_number()
    {
        await AskAndConfirm("612345601", Phone);
        for (var i = 0; i < 19; i++)
        {
            _time.Advance(TimeSpan.FromMinutes(70));
            await Unlimited("612345601");
        }

        _time.Advance(TimeSpan.FromMinutes(2));
        await Unlimited("612345601");

        Assert.Equal(21, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_a_confirmation_older_than_90_days_gives_no_priority_any_more()
    {
        await AskAndConfirm("612345601", Phone);
        _time.Advance(TimeSpan.FromDays(90));
        await AskOthers(7);

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345601", device: Phone));
    }

    [Fact]
    public async Task R4_a_confirmation_of_89_days_still_gives_priority()
    {
        await AskAndConfirm("612345601", Phone);
        _time.Advance(TimeSpan.FromDays(89));
        await AskOthers(7);

        await Ask("612345601", device: Phone);

        Assert.Equal(9, _sender.Sent.Count);
    }

    [Fact]
    public async Task R7_a_confirmed_phone_gets_ten_codes_a_day_at_most()
    {
        await AskAndConfirm("612345601", Phone);
        for (var i = 0; i < 9; i++)
        {
            _time.Advance(TimeSpan.FromMinutes(70));
            await Unlimited("612345601", Phone);
        }

        _time.Advance(TimeSpan.FromMinutes(70));
        var refusal = await Assert.ThrowsAsync<OtpTooManyRequests>(() => Unlimited("612345601", Phone));

        // Le premier des dix codes sort de la fenêtre 24 heures après lui, soit dans 740 minutes.
        Assert.Equal(44400, refusal.RetryAfterSeconds);
    }

    [Fact]
    public async Task R7_only_the_three_phones_that_confirmed_last_are_known_to_a_number()
    {
        await ConfirmFromPhones(4);
        await TwentyCodesFromUnknownPhones("612345601");

        // Le deuxième téléphone est connu : il passe malgré les 20 codes du jour. Le premier est redevenu un inconnu.
        await Unlimited("612345601", PhoneNumbered(2));
        _time.Advance(TimeSpan.FromMinutes(2));
        await Assert.ThrowsAsync<OtpTooManyRequests>(() => Unlimited("612345601", PhoneNumbered(1)));
    }

    [Fact]
    public async Task R7_a_phone_that_confirms_again_becomes_the_latest_one()
    {
        await ConfirmFromPhones(3);
        await AskAndConfirm("612345601", PhoneNumbered(1));
        _time.Advance(TimeSpan.FromMinutes(70));
        await AskAndConfirm("612345601", PhoneNumbered(4));
        _time.Advance(TimeSpan.FromMinutes(70));
        await TwentyCodesFromUnknownPhones("612345601");

        await Unlimited("612345601", PhoneNumbered(1));
        _time.Advance(TimeSpan.FromMinutes(2));
        await Assert.ThrowsAsync<OtpTooManyRequests>(() => Unlimited("612345601", PhoneNumbered(2)));
    }

    [Fact]
    public async Task R4_the_priority_holds_for_the_fifth_code_of_a_number_in_a_day()
    {
        await AskAndConfirm("612345601", Phone);
        await SpacedCodes("612345601", 3, Phone);
        await AskOthers(3);
        _time.Advance(TimeSpan.FromMinutes(70));

        await Ask("612345601", device: Phone);

        Assert.Equal(8, _sender.Sent.Count);
    }

    [Fact]
    public async Task R4_the_sixth_code_of_a_number_in_a_day_is_an_ordinary_request_again()
    {
        await AskAndConfirm("612345601", Phone);
        await SpacedCodes("612345601", 4, Phone);
        await AskOthers(2);
        _time.Advance(TimeSpan.FromMinutes(70));

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345601", device: Phone));
    }

    [Fact]
    public async Task R4_the_deletion_code_is_ordinary_too_after_five_codes_of_the_number()
    {
        SeedDeletingAccount();
        await SpacedCodes("655555555", 5);
        await AskOthers(2);
        _time.Advance(TimeSpan.FromMinutes(1));

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(DeleteCode);
    }

    [Fact]
    public async Task R4_the_first_ordinary_refusal_is_reported_even_though_the_budget_is_not_full()
    {
        await AskOthers(7);
        Assert.Empty(_alerts.OrdinaryRefused);

        await Assert.ThrowsAsync<OtpDailyBudgetReached>(() => Ask("612345699"));

        Assert.Equal(["CM"], _alerts.OrdinaryRefused);
        Assert.Empty(_alerts.Countries);
    }

    private static Guid PhoneNumbered(int number) => Guid.Parse($"0193d5a0-0000-7000-8000-0000000001d{number}");

    private async Task ConfirmFromPhones(int count)
    {
        for (var i = 1; i <= count; i++)
        {
            await AskAndConfirm("612345601", PhoneNumbered(i));
            _time.Advance(TimeSpan.FromMinutes(70));
        }
    }

    private async Task SpacedCodes(string number, int count, Guid? device = default)
    {
        for (var i = 0; i < count; i++)
        {
            _time.Advance(TimeSpan.FromMinutes(70));
            await Ask(number, device: device);
        }
    }

    private async Task TwentyCodesFromUnknownPhones(string number)
    {
        for (var i = 0; i < 20; i++)
        {
            await Unlimited(number);
            _time.Advance(TimeSpan.FromMinutes(70));
        }
    }

    private void SeedDeletingAccount() =>
        _users.Seed(User.Restore(Account, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237655555555"), version: 0));

    private Task<RequestAccountDeletionCodeResponse> DeleteCode() =>
        Requests().Handle(new RequestAccountDeletionCodeCommand(Account, OtpChannel.Sms, DeviceId: null));

    private OtpRequests Requests(int budget = 10) =>
        new(_countries, _codes, _users, _sender, _ids, _time, AnOtpPolicy.Default(dailyBudget: budget), _alerts);

    private async Task AskOthers(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await Ask($"61234560{i}".Replace("612345601", "612345690", StringComparison.Ordinal));
        }
    }

    private Task<RequestOtpCodeResponse> Ask(string number, string country = "CM", Guid? device = null) =>
        Requests().Handle(Command(number, country, device));

    /// <summary>Sans budget en jeu : seules les limites du numéro jouent.</summary>
    private Task<RequestOtpCodeResponse> Unlimited(string number, Guid? device = null) =>
        Requests(budget: 1_000).Handle(Command(number, "CM", device));

    private static RequestOtpCodeCommand Command(string number, string country, Guid? device) =>
        new(country, number, OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", device);

    private async Task AskAndConfirm(string number, Guid device)
    {
        await Ask(number, device: device);
        var hasher = new FakeIdentityHasher();
        var fingerprint = hasher.Fingerprint(PhoneNumber.FromE164("+237" + number));
        var code = await _codes.LockAndLoadLatest(fingerprint, TestContext.Current.CancellationToken);
        code!.Verify(hasher.HashCode(fingerprint, "123456"), new DeviceId(device), _ids.NewId(), _time.GetUtcNow(), AnOtpPolicy.Default());
        await _codes.Save(code, TestContext.Current.CancellationToken);
    }
}