using CvIa.Application.Admin.Commands.RecordAdminAction;
using CvIa.Application.Admin.Subscribers;
using CvIa.Domain.Identity;
using CvIa.Domain.Shared;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Admin;

/// <summary>UC-073 : chaque action d'administration laisse une ligne.</summary>
public sealed class AdministrativeActionsAreJournaledTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Actor = Guid.Parse("0193d5a0-0000-7000-8000-0000000000aa");
    private static readonly Guid Target = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    [Fact]
    public async Task UC073_R1_an_action_is_journaled_with_who_when_what_and_the_values_before_and_after()
    {
        var journal = new InMemoryAdminAuditRepository();
        var commands = new HandlersCommandDispatcher()
            .Register(new RecordAdminActionHandler(journal, new SequentialIdGenerator()));

        await new WhenAdministrativeActionTaken(commands).Handle(new AdminRoleGranted(Target, Actor, Now), TestContext.Current.CancellationToken);

        var entry = Assert.Single(journal.Entries);
        Assert.Equal(Guid.Parse("0193d5a0-0000-7000-8000-000000000001"), entry.Id);
        Assert.Equal((Actor, "admin_role.granted", Target.ToString(), Now), (entry.ActorId, entry.Action, entry.TargetId, entry.OccurredAt));
        Assert.Equal(new AuditedChange("is_admin", "false", "true"), Assert.Single(entry.Changes));
        Assert.Null(entry.Reason);
    }
}