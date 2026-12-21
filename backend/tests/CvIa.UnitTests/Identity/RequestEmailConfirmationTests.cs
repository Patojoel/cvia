using CvIa.Application.Identity.Commands.RequestEmailConfirmation;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-008 : ajouter un e-mail (le handler orchestre, les règles de l'agrégat sont dans EmailConfirmationTests).</summary>
public sealed class RequestEmailConfirmationTests
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid OtherId = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryUserRepository _users = new();
    private readonly RecordingEmailSender _sender = new();
    private readonly FakeIdentityHasher _hasher = new();

    public RequestEmailConfirmationTests() => _tokens = new FakeEmailConfirmationTokens(_hasher);
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly FakeEmailConfirmationTokens _tokens;

    [Fact]
    public async Task A5_the_address_is_kept_unverified_and_the_link_is_sent_with_the_token()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr));

        var response = await Handle(new RequestEmailConfirmationCommand(UserId, "Awa@Mail.CM"));

        var saved = Assert.Single(_users.Saved);
        Assert.Equal(new UserEmail("awa@mail.cm", null), saved.Email);
        Assert.Equal(_hasher.HashEmailToken("token-1"), saved.EmailConfirmation!.TokenHash);
        var mail = Assert.Single(_sender.Sent);
        Assert.Equal("awa@mail.cm", mail.Address);
        Assert.Equal("https://front.test/email/confirm?token=token-1", mail.Link);
        Assert.Equal(new RequestEmailConfirmationResponse(UserId, "awa@mail.cm", Now.AddHours(24)), response);
    }

    [Fact]
    public async Task A7_the_mail_is_written_in_the_language_of_the_account()
    {
        _users.Seed(Account(UserId, UiLanguage.En));

        await Handle(new RequestEmailConfirmationCommand(UserId, "awa@mail.cm"));

        Assert.Equal(UiLanguage.En, Assert.Single(_sender.Sent).Language);
    }

    [Fact]
    public async Task A5_adding_again_sends_a_new_link_and_only_the_last_hash_is_kept()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr));
        await Handle(new RequestEmailConfirmationCommand(UserId, "awa@mail.cm"));

        await Handle(new RequestEmailConfirmationCommand(UserId, "awa@gmail.com"));

        Assert.Equal(2, _sender.Sent.Count);
        var saved = Assert.Single(_users.Saved);
        Assert.Equal("awa@gmail.com", saved.Email!.Address);
        Assert.Equal(_hasher.HashEmailToken("token-2"), saved.EmailConfirmation!.TokenHash);
    }

    [Fact]
    public async Task A3_a_verified_email_refuses_the_request_and_sends_nothing()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr, new UserEmail("awa@mail.cm", Now.AddDays(-1))));

        await Assert.ThrowsAsync<EmailAlreadyVerified>(() => Handle(new RequestEmailConfirmationCommand(UserId, "other@mail.cm")));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task A4_an_address_verified_on_another_account_is_refused_and_nothing_is_sent_or_saved()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr));
        _users.Seed(Account(OtherId, UiLanguage.Fr, new UserEmail("awa@mail.cm", Now.AddDays(-1))));

        var refusal = await Assert.ThrowsAsync<EmailTaken>(() => Handle(new RequestEmailConfirmationCommand(UserId, "Awa@mail.cm")));

        Assert.Equal("EMAIL_TAKEN", refusal.Code);
        Assert.Empty(_sender.Sent);
        Assert.Null(_users.Saved.Single(u => u.Id == UserId).Email);
    }

    [Fact]
    public async Task A4_an_address_only_pending_on_another_account_does_not_block()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr));
        _users.Seed(Account(OtherId, UiLanguage.Fr, new UserEmail("awa@mail.cm", null)));

        await Handle(new RequestEmailConfirmationCommand(UserId, "awa@mail.cm"));

        Assert.Single(_sender.Sent);
    }

    [Fact]
    public async Task A1_an_account_that_no_longer_exists_is_a_not_found_error()
    {
        await Assert.ThrowsAsync<UserNotFound>(() => Handle(new RequestEmailConfirmationCommand(UserId, "awa@mail.cm")));
    }

    [Fact]
    public async Task A_delivery_failure_is_propagated_so_that_the_transaction_is_cancelled()
    {
        _users.Seed(Account(UserId, UiLanguage.Fr));
        _sender.FailWith = new EmailDeliveryFailed();

        await Assert.ThrowsAsync<EmailDeliveryFailed>(() => Handle(new RequestEmailConfirmationCommand(UserId, "awa@mail.cm")));
    }

    [Fact]
    public void The_command_and_the_message_never_print_the_link_token()
    {
        var text = new CvIa.Application.Identity.Ports.EmailConfirmationMessage("awa@mail.cm", "https://x/?token=SECRET", UiLanguage.Fr).ToString();

        Assert.DoesNotContain("SECRET", text, StringComparison.Ordinal);
    }

    private static User Account(Guid id, UiLanguage language, UserEmail? email = null) =>
        User.Restore(id, "CM", language, PhoneNumber.FromE164("+237612345678"), version: 0, email);

    private Task<RequestEmailConfirmationResponse> Handle(RequestEmailConfirmationCommand command) =>
        new RequestEmailConfirmationHandler(_users, _tokens, new FakeEmailConfirmationLinks(), _sender, _clock)
            .Handle(command, CancellationToken.None);
}