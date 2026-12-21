using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Identity;

public sealed class OneTimeCodeIssuanceTests
{
    private static readonly DateTimeOffset T10 = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly OtpPolicy Policy = AnOtpPolicy.Default();

    // --- R4 : numéro bloqué ---

    [Fact]
    public void R4_a_locked_number_gets_no_code_one_second_before_the_end_of_the_lock()
    {
        var history = Number(new SentCode(T10.AddMinutes(-20), Rejections(T10.AddMinutes(-2), T10.AddMinutes(-1), T10)));

        var refusal = Assert.Throws<PhoneNumberLocked>(() => Issue(history, now: T10.AddMinutes(14).AddSeconds(59)));

        Assert.Equal("PHONE_NUMBER_LOCKED", refusal.Code);
        Assert.Equal(1, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R4_a_locked_number_gets_a_code_when_the_lock_ends_to_the_second()
    {
        var history = Number(new SentCode(T10.AddMinutes(-20), Rejections(T10.AddMinutes(-2), T10.AddMinutes(-1), T10)));

        var code = Issue(history, now: T10.AddMinutes(15));

        Assert.NotNull(code);
    }

    [Fact]
    public void R4_the_lock_counts_from_the_third_failure_and_tells_the_remaining_time()
    {
        var history = Number(new SentCode(T10.AddMinutes(-20), Rejections(T10.AddMinutes(-9), T10.AddMinutes(-8), T10.AddMinutes(-7))));

        var refusal = Assert.Throws<PhoneNumberLocked>(() => Issue(history, now: T10));

        Assert.Equal(8 * 60, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R4_two_failures_do_not_lock_the_number()
    {
        var history = Number(new SentCode(T10.AddSeconds(-61), Rejections(T10.AddSeconds(-30), T10.AddSeconds(-20))));

        Assert.NotNull(Issue(history, now: T10));
    }

    [Fact]
    public void R4_comes_before_the_resend_delay()
    {
        var history = Number(new SentCode(T10.AddSeconds(-5), Rejections(T10.AddSeconds(-4), T10.AddSeconds(-3), T10.AddSeconds(-2))));

        Assert.Throws<PhoneNumberLocked>(() => Issue(history, now: T10));
    }

    // --- R5 : 60 s entre deux codes ---

    [Fact]
    public void R5_a_resend_after_59_seconds_is_refused_with_one_second_left()
    {
        var history = Number(new SentCode(T10, []));

        var refusal = Assert.Throws<OtpResendTooEarly>(() => Issue(history, now: T10.AddSeconds(59)));

        Assert.Equal("OTP_RESEND_TOO_EARLY", refusal.Code);
        Assert.Equal(1, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R5_a_resend_after_60_seconds_is_accepted()
    {
        var history = Number(new SentCode(T10, []));

        Assert.NotNull(Issue(history, now: T10.AddSeconds(60)));
    }

    [Fact]
    public void R5_the_delay_counts_from_the_latest_code_even_when_it_is_listed_first()
    {
        var history = Number(new SentCode(T10.AddMinutes(-30), []), new SentCode(T10.AddSeconds(-10), []));

        var refusal = Assert.Throws<OtpResendTooEarly>(() => Issue(history, now: T10));

        Assert.Equal(50, refusal.RetryAfterSeconds);
    }

    // --- R6 : 5 codes par couple (numéro, appareil) et par heure glissante ---

    [Fact]
    public void R6_the_fifth_code_in_the_hour_is_sent()
    {
        var history = Number(Sent(T10, 4, apartSeconds: 600));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(40)));
    }

    [Fact]
    public void R6_the_sixth_code_is_refused_with_the_time_until_the_oldest_one_leaves_the_window()
    {
        var history = Number(Sent(T10, 5, apartSeconds: 480));   // 10:00, 10:08, 10:16, 10:24, 10:32

        var refusal = Assert.Throws<OtpTooManyRequests>(() => Issue(history, now: T10.AddMinutes(50)));

        Assert.Equal("OTP_TOO_MANY_REQUESTS", refusal.Code);
        Assert.Equal(10 * 60, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R6_the_window_slides_at_exactly_one_hour_after_the_oldest_code()
    {
        var history = Number(Sent(T10, 5, apartSeconds: 480));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(60)));
    }

    [Fact]
    public void R6_one_second_before_the_hour_the_oldest_code_still_counts()
    {
        var history = Number(Sent(T10, 5, apartSeconds: 480));

        Assert.Throws<OtpTooManyRequests>(() => Issue(history, now: T10.AddMinutes(60).AddSeconds(-1)));
    }

    [Fact]
    public void R6_codes_older_than_the_window_do_not_count()
    {
        var history = Number(Sent(T10.AddHours(-3), 5, apartSeconds: 60));

        Assert.NotNull(Issue(history, now: T10));
    }

    [Fact]
    public void R6_codes_sent_to_the_number_from_other_devices_do_not_use_up_this_devices_five()
    {
        var history = Number(Sent(T10, 9, apartSeconds: 300, device: OtherDevice));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(50)));
    }

    [Fact]
    public void R6_a_global_ceiling_of_ten_codes_per_number_applies_whatever_the_device()
    {
        var history = Number(Sent(T10, 5, apartSeconds: 300, device: OtherDevice).Concat(Sent(T10.AddMinutes(30), 5, apartSeconds: 60, device: new DeviceId(Guid.CreateVersion7()))));

        var refusal = Assert.Throws<OtpTooManyRequests>(() => Issue(history, now: T10.AddMinutes(50)));

        Assert.Equal(10 * 60, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R6_the_ninth_code_of_a_number_from_four_devices_is_sent()
    {
        var history = Number(Sent(T10, 9, apartSeconds: 300, device: OtherDevice));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(50)));
    }

    // --- R7 : 10 codes par appareil et par heure glissante ---

    [Fact]
    public void R7_the_tenth_code_of_a_device_is_sent()
    {
        var history = Device(SentAt(T10, 9, apartSeconds: 300));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(50)));
    }

    [Fact]
    public void R7_the_eleventh_code_of_a_device_is_refused_whatever_the_number()
    {
        var history = Device(SentAt(T10, 10, apartSeconds: 300));   // 10:00 … 10:45

        var refusal = Assert.Throws<OtpTooManyRequests>(() => Issue(history, now: T10.AddMinutes(50)));

        Assert.Equal(10 * 60, refusal.RetryAfterSeconds);
    }

    [Fact]
    public void R7_the_window_of_a_device_slides_at_exactly_one_hour()
    {
        var history = Device(SentAt(T10, 10, apartSeconds: 300));

        Assert.NotNull(Issue(history, now: T10.AddMinutes(60)));
    }

    // --- R8 : le code créé ---

    [Fact]
    public void R8_the_code_is_valid_for_five_minutes_from_its_sending()
    {
        var snapshot = Issue(OneTimeCodeHistory.Empty, now: T10).ToSnapshot();

        Assert.Equal(T10, snapshot.SentAt);
        Assert.Equal(T10.AddSeconds(300), snapshot.ExpiresAt);
    }

    [Fact]
    public void R8_the_code_keeps_its_hash_device_and_context_but_no_clear_code()
    {
        var snapshot = Issue(OneTimeCodeHistory.Empty, now: T10).ToSnapshot();

        Assert.Equal(new byte[] { 1, 2, 3 }, snapshot.CodeHash);
        Assert.Equal("CM", snapshot.Context.CountryCode);
        Assert.Equal(OtpChannel.Sms, snapshot.Context.Channel);
        Assert.Equal("2026-12-20", snapshot.Context.TermsVersion);
        Assert.Equal(0, snapshot.Version);
    }

    [Fact]
    public void R8_a_new_code_records_no_event_because_nobody_else_cares()
    {
        Assert.Empty(Issue(OneTimeCodeHistory.Empty, now: T10).PullEvents());
    }

    // --- Mise en place ---

    private static OneTimeCode Issue(OneTimeCodeHistory history, DateTimeOffset now) =>
        OneTimeCodeIssuance.Issue(history, Policy, now, new NewOneTimeCode(
            Guid.Parse("0193d5a0-0000-7000-8000-000000000001"),
            PhoneNumberFingerprint.FromBytes(new byte[32]),
            ThisDevice,
            [1, 2, 3],
            new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20")));

    private static OneTimeCodeHistory Number(params SentCode[] codes) => new(codes, []);

    private static OneTimeCodeHistory Number(IEnumerable<SentCode> codes) => new([.. codes], []);

    private static OneTimeCodeHistory Device(IEnumerable<DateTimeOffset> sentAt) => new([], [.. sentAt]);

    private static DateTimeOffset[] Rejections(params DateTimeOffset[] at) => at;

    private static readonly DeviceId ThisDevice = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1"));
    private static readonly DeviceId OtherDevice = new(Guid.Parse("0193d5a0-0000-7000-8000-0000000000d2"));

    private static IEnumerable<SentCode> Sent(DateTimeOffset first, int count, int apartSeconds, DeviceId? device = null) =>
        SentAt(first, count, apartSeconds).Select(at => new SentCode(at, [], device ?? ThisDevice));

    private static IEnumerable<DateTimeOffset> SentAt(DateTimeOffset first, int count, int apartSeconds) =>
        Enumerable.Range(0, count).Select(i => first.AddSeconds(i * apartSeconds));
}