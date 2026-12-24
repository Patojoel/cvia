using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-070 et UC-071 : accorder et retirer le rôle admin.</summary>
public sealed class AdminRoleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly PhoneNumber Phone = PhoneNumber.FromE164("+237612345678");

    [Fact]
    public void UC070_R2_an_account_without_a_verified_number_cannot_become_admin()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, phoneNumber: null, version: 0);

        var refusal = Assert.Throws<AdminRequiresVerifiedPhone>(() => user.GrantAdminRole(null, Now));

        Assert.Equal("ADMIN_REQUIRES_VERIFIED_PHONE", refusal.Code);
        Assert.False(user.IsAdmin);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC070_R3_an_account_being_deleted_cannot_become_admin()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0, deletion: new UserDeletion(Now, "sms"));

        Assert.Throws<AccountDeletionPending>(() => user.GrantAdminRole(null, Now));
        Assert.False(user.IsAdmin);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC070_R4_granting_the_role_to_an_admin_changes_nothing_and_records_nothing()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 2, adminRole: new AdminRole(Now.AddDays(-1)));

        var isGranted = user.GrantAdminRole(null, Now);

        Assert.False(isGranted);
        Assert.Equal(new AdminRole(Now.AddDays(-1)), user.ToSnapshot().AdminRole);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC070_S1_an_account_with_a_verified_number_becomes_admin_and_the_fact_is_recorded()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        var isGranted = user.GrantAdminRole(null, Now);

        Assert.True(isGranted);
        Assert.Equal(new AdminRole(Now), user.ToSnapshot().AdminRole);
        Assert.Equal(new AdminRoleGranted(Id, null, Now), Assert.Single(user.PullEvents()));
    }

    [Fact]
    public void UC071_R3_revoking_the_role_of_a_plain_account_changes_nothing()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0);

        var isRevoked = user.RevokeAdminRole(null, Now);

        Assert.False(isRevoked);
        Assert.Empty(user.PullEvents());
    }

    [Fact]
    public void UC071_R2_revoking_the_role_keeps_the_account_and_records_the_fact()
    {
        var user = User.Restore(Id, "CM", UiLanguage.Fr, Phone, version: 0, adminRole: new AdminRole(Now.AddDays(-1)));

        var isRevoked = user.RevokeAdminRole(null, Now);

        Assert.True(isRevoked);
        Assert.False(user.IsAdmin);
        Assert.Equal(Phone, user.ToSnapshot().PhoneNumber);
        Assert.Equal(new AdminRoleRevoked(Id, null, Now), Assert.Single(user.PullEvents()));
    }
}