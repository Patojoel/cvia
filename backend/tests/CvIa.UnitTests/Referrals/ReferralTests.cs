using CvIa.Domain.Referrals;

namespace CvIa.UnitTests.Referrals;

/// <summary>UC-105, UC-106 : un parrain par filleul, une récompense par filleul, un plafond par parrain.</summary>
public sealed class ReferralTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Referred = Guid.CreateVersion7();
    private static readonly Guid Referrer = Guid.CreateVersion7();

    [Fact]
    public void UC105_R2_nobody_is_their_own_referrer()
    {
        Assert.Null(Referral.Link(Referred, Referred, Now));
        Assert.Equal(Referrer, Referral.Link(Referred, Referrer, Now)!.ReferrerId);
    }

    [Theory]
    [InlineData("ABCD2345", true)]
    [InlineData("ABCD234", false)]
    [InlineData("ABCD2340", false)]
    [InlineData("abcd2345", false)]
    public void UC105_R1_a_code_has_8_characters_that_cannot_be_confused(string code, bool isValid)
    {
        if (isValid)
        {
            Assert.Equal(code, ReferralCode.Give(Referred, code, Now).Code);
            return;
        }

        Assert.Throws<ArgumentException>(() => ReferralCode.Give(Referred, code, Now));
    }

    [Fact]
    public void UC105_R2_a_code_typed_in_lower_case_is_the_same() => Assert.Equal("ABCD2345", ReferralRules.Normalize(" abcd2345 "));

    [Fact]
    public void UC106_R3_R4_only_the_first_top_up_rewards_both()
    {
        var referral = Referral.Restore(Referred, Referrer, Now, reward: null);
        var payment = Guid.CreateVersion7();

        Assert.True(referral.RewardFor(payment, recentRewards: 0, Now));
        Assert.False(referral.RewardFor(Guid.CreateVersion7(), recentRewards: 0, Now.AddDays(1)));

        Assert.Equal(new ReferralReward(payment, 5, 5, Now), referral.Reward);
        Assert.Equal(new ReferralRewarded(Referred, Referrer, payment, 5, 5, Now), Assert.Single(referral.PullEvents()));
    }

    [Theory]
    [InlineData(19, 5)]
    [InlineData(20, 0)]
    public void UC106_R5_beyond_20_rewards_in_30_days_only_the_referred_person_receives_credits(int recentRewards, int referrerCredits)
    {
        var referral = Referral.Restore(Referred, Referrer, Now, reward: null);

        referral.RewardFor(Guid.CreateVersion7(), recentRewards, Now);

        Assert.Equal((5, referrerCredits), (referral.Reward!.Credits, referral.Reward.ReferrerCredits));
    }
}