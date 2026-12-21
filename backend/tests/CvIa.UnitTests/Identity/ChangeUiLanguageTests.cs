using CvIa.Application.Identity.Commands.ChangeUiLanguage;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Identity;

public sealed class ChangeUiLanguageTests
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    private readonly InMemoryUserRepository _users = new();

    [Fact]
    public async Task R5_the_account_takes_the_chosen_language_and_the_response_says_it_changed()
    {
        _users.Seed(User.Restore(UserId, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237612345678"), version: 0));

        var response = await Handle(new ChangeUiLanguageCommand(UserId, UiLanguage.En));

        Assert.Equal(new ChangeUiLanguageResponse(UserId, "en", IsChanged: true), response);
        Assert.Equal(UiLanguage.En, Assert.Single(_users.Saved).Language);
        Assert.Equal(1, _users.Saved[0].Version);
    }

    [Fact]
    public async Task R3_choosing_the_active_language_is_not_an_error_and_writes_nothing()
    {
        _users.Seed(User.Restore(UserId, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237612345678"), version: 0));

        var response = await Handle(new ChangeUiLanguageCommand(UserId, UiLanguage.Fr));

        Assert.Equal(new ChangeUiLanguageResponse(UserId, "fr", IsChanged: false), response);
        Assert.Equal(0, Assert.Single(_users.Saved).Version);
        Assert.Equal(0, _users.WriteCount);
    }

    [Fact]
    public async Task R1_an_account_that_no_longer_exists_is_a_not_found_error()
    {
        await Assert.ThrowsAsync<UserNotFound>(() => Handle(new ChangeUiLanguageCommand(UserId, UiLanguage.En)));
    }

    [Fact]
    public void R8_the_command_is_replayed_once_after_a_version_conflict()
    {
        Assert.IsAssignableFrom<IRetriedOnConcurrencyConflict>(new ChangeUiLanguageCommand(UserId, UiLanguage.En));
    }

    private Task<ChangeUiLanguageResponse> Handle(ChangeUiLanguageCommand command) =>
        new ChangeUiLanguageHandler(_users).Handle(command, CancellationToken.None);
}