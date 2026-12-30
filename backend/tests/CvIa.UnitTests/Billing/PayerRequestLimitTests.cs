using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-023 R15 : cinq demandes de paiement par heure à un même numéro, tous comptes confondus.</summary>
public sealed class PayerRequestLimitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void R15_the_fifth_request_of_the_hour_passes() => PayerRequestLimit.EnsureAllows(MinutesAgo(5, 10, 20, 59), Now);

    [Fact]
    public void R15_the_sixth_request_waits_until_the_oldest_of_the_last_five_leaves_the_hour()
    {
        var refusal = Assert.Throws<PayerNumberLimitReached>(() => PayerRequestLimit.EnsureAllows(MinutesAgo(5, 10, 20, 30, 50), Now));

        Assert.Equal(("PAYER_NUMBER_LIMIT_REACHED", 600), (refusal.Code, refusal.RetryAfterSeconds));
    }

    /// <summary>L'attente exacte dirait à la seconde près quand ce numéro a été sollicité par d'autres.</summary>
    [Fact]
    public void R15_the_wait_is_rounded_up_to_five_minutes()
    {
        var refusal = Assert.Throws<PayerNumberLimitReached>(() => PayerRequestLimit.EnsureAllows(MinutesAgo(5, 10, 20, 30, 47), Now));

        Assert.Equal(900, refusal.RetryAfterSeconds);
    }

    /// <summary>Une attente arrondie depuis maintenant se devinerait en répétant la demande.</summary>
    [Fact]
    public void R15_two_refusals_announce_the_same_time()
    {
        var requests = MinutesAgo(5, 10, 20, 30, 47);

        var first = Assert.Throws<PayerNumberLimitReached>(() => PayerRequestLimit.EnsureAllows(requests, Now));
        var second = Assert.Throws<PayerNumberLimitReached>(() => PayerRequestLimit.EnsureAllows(requests, Now.AddMinutes(3)));

        Assert.Equal((900, 720), (first.RetryAfterSeconds, second.RetryAfterSeconds));
    }

    [Fact]
    public void The_payer_number_is_masked_when_written_as_text() =>
        Assert.Equal("+237•••••••78", PayerPhoneNumber.FromNational("612345678", "+237", 9).ToString());

    [Fact]
    public void R15_a_request_made_exactly_one_hour_ago_no_longer_counts() =>
        PayerRequestLimit.EnsureAllows(MinutesAgo(5, 10, 20, 30, 60), Now);

    private static DateTimeOffset[] MinutesAgo(params int[] minutes) => [.. minutes.Select(m => Now.AddMinutes(-m))];
}