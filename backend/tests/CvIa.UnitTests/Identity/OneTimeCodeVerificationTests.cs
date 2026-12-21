using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Identity;

public sealed class OneTimeCodeVerificationTests
{
    private static readonly DateTimeOffset Sent = AnExistingOneTimeCode.SentAt;
    private static readonly OtpPolicy Policy = AnOtpPolicy.Default();
    private static readonly DeviceId Device = AnExistingOneTimeCode.Device;
    private static readonly DeviceId Other = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000d2"));

    [Fact]
    public void R5_the_right_hash_confirms_and_returns_the_number_and_the_context_of_the_request()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        var confirmation = code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy);

        Assert.Equal(AnExistingOneTimeCode.Fingerprint, confirmation.PhoneFingerprint);
        Assert.Equal("CM", confirmation.Context.CountryCode);
        var recorded = Assert.Single(code.ToSnapshot().NewVerifications);
        Assert.Equal(VerificationOutcome.Confirmed, recorded.Outcome);
        Assert.Equal(Device, recorded.Device);
    }

    [Fact]
    public void R1_a_wrong_hash_is_recorded_as_rejected_and_refused_with_the_remaining_attempts()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        var refusal = Assert.Throws<OtpInvalid>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));

        Assert.Equal(2, refusal.RemainingAttempts);
        Assert.IsAssignableFrom<IRecordedRefusal>(refusal);
        Assert.Equal(VerificationOutcome.Rejected, Assert.Single(code.ToSnapshot().NewVerifications).Outcome);
    }

    [Fact]
    public void R1_the_second_wrong_hash_leaves_one_attempt()
    {
        var code = AnExistingOneTimeCode.Sent().Rejected(Sent.AddSeconds(5)).Build();

        var refusal = Assert.Throws<OtpInvalid>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));

        Assert.Equal(1, refusal.RemainingAttempts);
    }

    [Fact]
    public void R2_the_third_wrong_hash_locks_the_number_for_15_minutes_and_is_recorded()
    {
        var code = AnExistingOneTimeCode.Sent().Rejected(Sent.AddSeconds(5)).Rejected(Sent.AddSeconds(8)).Build();

        var refusal = Assert.Throws<PhoneNumberLockedByAttempts>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));

        Assert.Equal(900, refusal.RetryAfterSeconds);
        Assert.IsAssignableFrom<IRecordedRefusal>(refusal);
        Assert.Single(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void R2_a_locked_number_refuses_even_the_right_hash_and_records_nothing_new()
    {
        var code = AnExistingOneTimeCode.Sent()
            .Rejected(Sent.AddSeconds(1)).Rejected(Sent.AddSeconds(2)).Rejected(Sent.AddSeconds(10)).Build();

        var refusal = Assert.Throws<PhoneNumberLocked>(() =>
            code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(100), Policy));

        Assert.Equal(810, refusal.RetryAfterSeconds);
        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void R2_the_lock_ends_exactly_15_minutes_after_the_third_rejection()
    {
        var third = Sent.AddSeconds(10);
        var locked = AnExistingOneTimeCode.Sent().Rejected(third).Rejected(third).Rejected(third).Build();

        Assert.Throws<PhoneNumberLocked>(() =>
            locked.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), third.AddMinutes(15).AddTicks(-1), Policy));
    }

    [Fact]
    public void R4_the_code_is_valid_until_the_last_second_and_expired_at_exactly_five_minutes()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(299), Policy);
        var expired = AnExistingOneTimeCode.Sent().Build();

        Assert.Throws<OtpExpired>(() =>
            expired.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(300), Policy));
        Assert.Empty(expired.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void R4_an_expired_code_with_a_wrong_hash_is_expired_not_rejected()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(301), Policy));
    }

    [Fact]
    public void R11_the_device_that_used_the_code_can_replay_it_for_60_seconds_and_a_new_confirmation_is_recorded()
    {
        var usedAt = Sent.AddSeconds(30);
        var code = AnExistingOneTimeCode.Sent().Confirmed(usedAt).Build();

        code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), usedAt.AddSeconds(59), Policy);

        Assert.Equal(VerificationOutcome.Confirmed, Assert.Single(code.ToSnapshot().NewVerifications).Outcome);
    }

    [Fact]
    public void R11_at_exactly_60_seconds_the_used_code_is_no_longer_valid()
    {
        var usedAt = Sent.AddSeconds(30);
        var code = AnExistingOneTimeCode.Sent().Confirmed(usedAt).Build();

        Assert.Throws<OtpNoLongerValid>(() =>
            code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), usedAt.AddSeconds(60), Policy));
    }

    [Fact]
    public void R12_a_device_other_than_the_one_that_asked_for_the_code_gets_expired_and_nothing_is_recorded()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Other, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));
        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void R12_three_wrong_codes_from_another_device_do_not_lock_the_number_for_the_real_device()
    {
        var code = AnExistingOneTimeCode.Sent().Build();
        for (var i = 0; i < 3; i++)
        {
            Assert.Throws<OtpExpired>(() => code.Verify(AnExistingOneTimeCode.WrongHash, Other, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));
        }

        code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(20), Policy);

        Assert.Equal(VerificationOutcome.Confirmed, Assert.Single(code.ToSnapshot().NewVerifications).Outcome);
    }

    [Fact]
    public void R12_another_device_cannot_replay_a_used_code_either()
    {
        var usedAt = Sent.AddSeconds(30);
        var code = AnExistingOneTimeCode.Sent().Confirmed(usedAt).Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.RightHash, Other, Guid.CreateVersion7(), usedAt.AddSeconds(5), Policy));
    }

    [Fact]
    public void R11_a_replay_by_the_same_device_with_another_code_is_no_longer_valid_and_records_nothing()
    {
        var usedAt = Sent.AddSeconds(30);
        var code = AnExistingOneTimeCode.Sent().Confirmed(usedAt).Build();

        Assert.Throws<OtpNoLongerValid>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), usedAt.AddSeconds(10), Policy));
        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void R5_a_used_code_stays_no_longer_valid_even_with_a_wrong_hash_and_records_nothing()
    {
        var usedAt = Sent.AddSeconds(30);
        var code = AnExistingOneTimeCode.Sent().Confirmed(usedAt).Build();

        Assert.Throws<OtpNoLongerValid>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), usedAt.AddSeconds(500), Policy));
        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    // --- UC-012 : un code d'ajout ne sert qu'au compte qui l'a demandé ---

    private static readonly Guid Account = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid OtherAccount = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a2");

    [Fact]
    public void UC012_R6_an_add_code_confirms_for_the_account_that_requested_it()
    {
        var code = AnExistingOneTimeCode.Sent().RequestedBy(Account).Build();

        code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy, requestedBy: Account);

        Assert.Equal(VerificationOutcome.Confirmed, Assert.Single(code.ToSnapshot().NewVerifications).Outcome);
    }

    [Fact]
    public void UC012_R6_a_sign_in_code_cannot_add_a_number_and_records_nothing()
    {
        var code = AnExistingOneTimeCode.Sent().Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy, requestedBy: Account));

        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void UC012_R6_an_add_code_is_refused_to_another_account_and_records_nothing()
    {
        var code = AnExistingOneTimeCode.Sent().RequestedBy(Account).Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.WrongHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy, requestedBy: OtherAccount));

        Assert.Empty(code.ToSnapshot().NewVerifications);
    }

    [Fact]
    public void UC012_R6_an_add_code_never_signs_in()
    {
        var code = AnExistingOneTimeCode.Sent().RequestedBy(Account).Build();

        Assert.Throws<OtpExpired>(() =>
            code.Verify(AnExistingOneTimeCode.RightHash, Device, Guid.CreateVersion7(), Sent.AddSeconds(10), Policy));

        Assert.Empty(code.ToSnapshot().NewVerifications);
    }
}