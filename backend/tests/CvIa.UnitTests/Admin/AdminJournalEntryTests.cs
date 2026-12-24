using CvIa.Domain.Admin;
using CvIa.Domain.Admin.Errors;
using CvIa.Domain.Shared;

namespace CvIa.UnitTests.Admin;

/// <summary>UC-073 : ce qu'une ligne du journal peut contenir.</summary>
public sealed class AdminJournalEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    private static AdminAuditEntry Record(
        string action = "credit_pack.revised", IReadOnlyList<AuditedChange>? changes = null, string? reason = null) =>
        AdminAuditEntry.Record(Id, null, action, "CM", changes ?? [new AuditedChange("price", "2500", "3000")], reason, Now);

    [Fact]
    public void UC073_refuses_an_action_outside_the_closed_list()
    {
        var refusal = Assert.Throws<AdminAuditEntryInvalid>(() => Record("user.deleted"));

        Assert.Equal("ADMIN_AUDIT_ENTRY_INVALID", refusal.Code);
    }

    [Fact]
    public void UC073_refuses_more_than_twenty_changes()
    {
        var changes = Enumerable.Range(1, 21).Select(i => new AuditedChange($"f{i}", null, "1")).ToList();

        Assert.Throws<AdminAuditEntryInvalid>(() => Record(changes: changes));
    }

    [Theory]
    [InlineData(41, 1, 1)]
    [InlineData(1, 201, 1)]
    [InlineData(1, 1, 201)]
    public void UC073_refuses_a_field_or_a_value_that_is_too_long(int field, int before, int after)
    {
        var change = new AuditedChange(new string('f', field), new string('b', before), new string('a', after));

        Assert.Throws<AdminAuditEntryInvalid>(() => Record(changes: [change]));
    }

    [Fact]
    public void UC073_refuses_a_reason_longer_than_five_hundred_characters()
    {
        Assert.Throws<AdminAuditEntryInvalid>(() => Record(reason: new string('r', 501)));
    }

    [Fact]
    public void UC073_refuses_a_target_longer_than_sixty_four_characters()
    {
        var refusal = Assert.Throws<AdminAuditEntryInvalid>(() =>
            AdminAuditEntry.Record(Id, null, "credit_pack.revised", new string('t', 65), [], null, Now));

        Assert.Equal("ADMIN_AUDIT_ENTRY_INVALID", refusal.Code);
        Assert.Equal(64, AdminAuditEntry.Record(Id, null, "credit_pack.revised", new string('t', 64), [], null, Now).TargetId.Length);
    }

    [Fact]
    public void UC073_refuses_two_changes_of_the_same_field()
    {
        var refusal = Assert.Throws<AdminAuditEntryInvalid>(() =>
            Record(changes: [new AuditedChange("price", "2500", "3000"), new AuditedChange("price", "3000", "3500")]));

        Assert.Equal("ADMIN_AUDIT_ENTRY_INVALID", refusal.Code);
    }

    [Fact]
    public void UC073_R1_keeps_who_when_what_and_the_values_before_and_after_at_the_limits()
    {
        var change = new AuditedChange(new string('f', 40), new string('b', 200), null);

        var entry = Record(changes: [change], reason: new string('r', 500));

        Assert.Equal((null, "credit_pack.revised", "CM", Now), (entry.ActorId, entry.Action, entry.TargetId, entry.OccurredAt));
        Assert.Equal([change], entry.Changes);
        Assert.Equal(500, entry.Reason!.Length);
    }
}