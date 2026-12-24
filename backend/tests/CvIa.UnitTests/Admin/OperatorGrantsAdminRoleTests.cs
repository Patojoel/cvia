using CvIa.Application.Identity.Commands.GrantAdminRole;
using CvIa.Application.Identity.Commands.RevokeAdminRole;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Admin;

/// <summary>UC-070 et UC-071 : l'exploitant désigne un compte par son numéro ou son identifiant.</summary>
public sealed class OperatorGrantsAdminRoleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid Unknown = Guid.Parse("0193d5a0-0000-7000-8000-0000000000ff");
    private const string Number = "+237612345678";

    private readonly InMemoryUserRepository _users = new();
    private readonly FakeTimeProvider _clock = new(Now);

    public OperatorGrantsAdminRoleTests() =>
        _users.Seed(User.Restore(Id, "CM", UiLanguage.Fr, PhoneNumber.FromE164(Number), version: 0));

    private Task<GrantAdminRoleResponse> Grant(Guid? userId, string? phone) =>
        new GrantAdminRoleHandler(_users, _clock).Handle(new GrantAdminRoleCommand(userId, phone), TestContext.Current.CancellationToken);

    private Task<RevokeAdminRoleResponse> Revoke(Guid? userId, string? phone) =>
        new RevokeAdminRoleHandler(_users, _clock).Handle(new RevokeAdminRoleCommand(userId, phone), TestContext.Current.CancellationToken);

    [Fact]
    public async Task UC070_R3_an_unknown_number_or_id_is_refused_and_nothing_changes()
    {
        await Assert.ThrowsAsync<UserNotFound>(() => Grant(null, "+237699999999"));
        await Assert.ThrowsAsync<UserNotFound>(() => Grant(Unknown, null));

        Assert.Empty(_users.Events);
        Assert.Equal(0, _users.WriteCount);
    }

    [Fact]
    public async Task UC070_R3_a_number_that_is_not_complete_is_refused()
    {
        await Assert.ThrowsAsync<PhoneNumberInvalid>(() => Grant(null, "612345678"));
    }

    [Fact]
    public async Task UC070_S1_the_account_found_by_its_number_becomes_admin_on_behalf_of_the_operator()
    {
        var response = await Grant(null, Number);

        Assert.Equal(new GrantAdminRoleResponse(Id, IsGranted: true), response);
        Assert.Equal(new AdminRole(Now), Assert.Single(_users.Saved).AdminRole);
        Assert.Equal(new AdminRoleGranted(Id, null, Now), Assert.Single(_users.Events));
    }

    [Fact]
    public async Task UC070_S5_granting_twice_writes_the_role_once()
    {
        await Grant(Id, null);

        var again = await Grant(Id, null);

        Assert.Equal(new GrantAdminRoleResponse(Id, IsGranted: false), again);
        Assert.Single(_users.Events);
        Assert.Equal(1, _users.WriteCount);
    }

    [Fact]
    public async Task UC071_S2_revoking_an_account_without_the_role_writes_nothing()
    {
        var response = await Revoke(Id, null);

        Assert.Equal(new RevokeAdminRoleResponse(Id, IsRevoked: false), response);
        Assert.Empty(_users.Events);
        Assert.Equal(0, _users.WriteCount);
    }

    [Fact]
    public async Task UC071_S1_the_operator_removes_the_role_of_an_admin()
    {
        await Grant(Id, null);

        var response = await Revoke(null, Number);

        Assert.Equal(new RevokeAdminRoleResponse(Id, IsRevoked: true), response);
        Assert.Null(Assert.Single(_users.Saved).AdminRole);
        Assert.Equal(new AdminRoleRevoked(Id, null, Now), _users.Events[^1]);
    }
}