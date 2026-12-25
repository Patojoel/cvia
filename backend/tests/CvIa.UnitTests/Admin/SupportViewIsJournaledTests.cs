using CvIa.Application.Admin.Commands.OpenSupportAccountView;
using CvIa.Application.Admin.Queries.GetSupportAccountView;
using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Admin;

/// <summary>UC-073 R4 et UC-075 : ouvrir la fiche d'un compte laisse une trace.</summary>
public sealed class SupportViewIsJournaledTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 14, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid AccountId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private static readonly SupportAccountViewReadModel View = new(
        new SupportAccountReadModel(Now, "CM", "en", true, false, false, null, false),
        new SupportBalanceReadModel(35, 5, Now.AddDays(10)),
        [],
        [],
        []);

    private readonly InMemoryAdminAuditRepository _journal = new();
    private readonly RecordingQueryDispatcher _queries = new();
    private bool _exists = true;

    [Fact]
    public async Task Opening_the_view_of_an_account_is_written_in_the_journal_without_any_personal_data()
    {
        var response = await Open();

        Assert.Equal(35, response.Balance.Available);
        var entry = Assert.Single(_journal.Entries);
        Assert.Equal("support_view.opened", entry.Action);
        Assert.Equal(AdminId, entry.ActorId);
        Assert.Equal(AccountId.ToString(), entry.TargetId);
        Assert.Equal(Now, entry.OccurredAt);
        Assert.Empty(entry.Changes);
        Assert.Null(entry.Reason);
    }

    [Fact]
    public async Task The_packs_of_the_view_are_named_in_the_language_of_the_admin()
    {
        await Open();

        var asked = Assert.Single(_queries.Sent.OfType<GetSupportAccountViewQuery>());
        Assert.Equal("en", asked.Language);
        Assert.Equal(AccountId, asked.AccountId);
    }

    [Fact]
    public async Task An_account_that_does_not_exist_is_refused_and_leaves_no_line()
    {
        _exists = false;

        await Assert.ThrowsAsync<AccountNotFound>(Open);

        Assert.Empty(_journal.Entries);
    }

    private Task<OpenSupportAccountViewResponse> Open()
    {
        _queries.Answer = query => query switch
        {
            GetAccountAccessQuery => new AccountAccessReadModel(_exists, IsBeingDeleted: false, IsAdmin: false),
            GetMeQuery me => new MeReadModel(me.UserId, "CM", "en", null, null, false, true, true),
            GetSupportAccountViewQuery => View,
            _ => throw new InvalidOperationException(query.GetType().Name),
        };
        return new OpenSupportAccountViewHandler(_queries, _journal, new SequentialIdGenerator(), new FakeTimeProvider(Now))
            .Handle(new OpenSupportAccountViewCommand(AdminId, AccountId), TestContext.Current.CancellationToken);
    }
}