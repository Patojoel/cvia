using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-008 et UC-009 : les règles du compte (agrégat <see cref="User"/>).</summary>
public sealed class EmailConfirmationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly byte[] Hash = [.. Enumerable.Repeat((byte)1, 32)];
    private static readonly byte[] OtherHash = [.. Enumerable.Repeat((byte)2, 32)];

    private static User Account(UserEmail? email = null, EmailConfirmation? pending = null) =>
        User.Restore(Id, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237612345678"), version: 0, email, pending);

    [Fact]
    public void A2_the_address_is_kept_lowercase_without_spaces_and_not_verified()
    {
        var user = Account();

        user.RequestEmailConfirmation("  Awa@Mail.CM ", Hash, Now);

        var snapshot = user.ToSnapshot();
        Assert.Equal(new UserEmail("awa@mail.cm", null), snapshot.Email);
        Assert.Equal(Now, snapshot.EmailConfirmation!.SentAt);
        Assert.Equal(Now.AddHours(24), snapshot.EmailConfirmation.ExpiresAt);
        Assert.Equal(Hash, snapshot.EmailConfirmation.TokenHash);
    }

    [Theory]
    [InlineData("awa@")]
    [InlineData("@mail.cm")]
    [InlineData("awa")]
    [InlineData("a wa@mail.cm")]
    [InlineData("awa@@mail.cm")]
    [InlineData("")]
    public void A2_a_malformed_address_is_refused_and_nothing_changes(string address)
    {
        var user = Account();

        Assert.Throws<EmailInvalid>(() => user.RequestEmailConfirmation(address, Hash, Now));

        Assert.Null(user.ToSnapshot().Email);
        Assert.Null(user.ToSnapshot().EmailConfirmation);
    }

    [Theory]
    [InlineData("a\u0000@mail.cm")]
    [InlineData("a\u0007wa@mail.cm")]
    [InlineData("awa@mail.cm\u202E")]
    [InlineData("a\u2028wa@mail.cm")]
    [InlineData("a\u200Fwa@mail.cm")]
    public void A2_an_address_with_control_or_direction_characters_is_refused(string address)
    {
        Assert.Throws<EmailInvalid>(() => Account().RequestEmailConfirmation(address, Hash, Now));
    }

    [Fact]
    public void A2_an_address_longer_than_254_characters_is_refused()
    {
        var tooLong = new string('a', 250) + "@m.cm";

        Assert.Throws<EmailInvalid>(() => Account().RequestEmailConfirmation(tooLong, Hash, Now));
    }

    [Fact]
    public void A3_an_account_that_already_has_a_verified_email_cannot_add_another()
    {
        var user = Account(new UserEmail("awa@mail.cm", Now.AddDays(-1)));

        var refusal = Assert.Throws<EmailAlreadyVerified>(() => user.RequestEmailConfirmation("other@mail.cm", Hash, Now));

        Assert.Equal("EMAIL_ALREADY_VERIFIED", refusal.Code);
        Assert.Equal("awa@mail.cm", user.ToSnapshot().Email!.Address);
        Assert.Null(user.ToSnapshot().EmailConfirmation);
    }

    [Fact]
    public void A5_adding_again_replaces_the_pending_address_and_its_link()
    {
        var user = Account();
        user.RequestEmailConfirmation("awa@mail.cm", Hash, Now);

        user.RequestEmailConfirmation("awa@gmail.com", OtherHash, Now.AddMinutes(5));

        var snapshot = user.ToSnapshot();
        Assert.Equal("awa@gmail.com", snapshot.Email!.Address);
        Assert.Equal(OtherHash, snapshot.EmailConfirmation!.TokenHash);
        Assert.Equal(Now.AddMinutes(5).AddHours(24), snapshot.EmailConfirmation.ExpiresAt);
    }

    [Fact]
    public void C2_a_confirmation_without_a_pending_link_is_invalid()
    {
        Assert.Throws<EmailLinkInvalid>(() => Account().ConfirmEmail(Now));
    }

    [Fact]
    public void C2_the_link_is_still_valid_one_second_before_24_hours()
    {
        var user = Account();
        user.RequestEmailConfirmation("awa@mail.cm", Hash, Now);

        user.ConfirmEmail(Now.AddHours(24).AddSeconds(-1));

        Assert.Equal(Now.AddHours(24).AddSeconds(-1), user.ToSnapshot().Email!.VerifiedAt);
    }

    [Fact]
    public void C2_the_link_is_expired_one_second_after_24_hours_and_the_address_stays_unverified()
    {
        var user = Account();
        user.RequestEmailConfirmation("awa@mail.cm", Hash, Now);

        var refusal = Assert.Throws<EmailLinkExpired>(() => user.ConfirmEmail(Now.AddHours(24).AddSeconds(1)));

        Assert.Equal("EMAIL_LINK_EXPIRED", refusal.Code);
        Assert.Null(user.ToSnapshot().Email!.VerifiedAt);
    }

    [Fact]
    public void C4_a_confirmation_verifies_the_address_and_uses_up_the_link()
    {
        var user = Account();
        user.RequestEmailConfirmation("awa@mail.cm", Hash, Now);

        user.ConfirmEmail(Now.AddHours(1));

        var snapshot = user.ToSnapshot();
        Assert.Equal(new UserEmail("awa@mail.cm", Now.AddHours(1)), snapshot.Email);
        Assert.Null(snapshot.EmailConfirmation);
        Assert.Throws<EmailLinkInvalid>(() => user.ConfirmEmail(Now.AddHours(2)));
    }

    [Fact]
    public void A_registered_account_does_not_record_any_event_for_its_email()
    {
        var user = Account();
        user.RequestEmailConfirmation("awa@mail.cm", Hash, Now);
        user.ConfirmEmail(Now);

        Assert.Empty(user.PullEvents());
    }
}