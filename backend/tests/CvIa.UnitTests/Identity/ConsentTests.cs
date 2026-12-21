using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Identity;

public sealed class ConsentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2026-01-01")]
    [InlineData("2026-12-20 ")]
    public void R3_a_missing_or_different_version_of_the_terms_is_refused(string? given)
    {
        var refusal = Assert.Throws<TermsNotAccepted>(() => Consent.Give(given, "2026-12-20", Now));

        Assert.Equal("TERMS_NOT_ACCEPTED", refusal.Code);
    }

    [Fact]
    public void R3_the_current_version_is_accepted_and_kept_with_its_date()
    {
        var consent = Consent.Give("2026-12-20", "2026-12-20", Now);

        Assert.Equal("2026-12-20", consent.TermsVersion);
        Assert.Equal(Now, consent.AcceptedAt);
    }
}