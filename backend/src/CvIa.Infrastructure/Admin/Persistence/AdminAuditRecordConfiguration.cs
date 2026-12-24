using CvIa.Domain.Admin;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Admin.Persistence;

/// <summary>
/// UC-073 : le journal. Aucune clé étrangère vers <c>users</c> (il survit à la purge, R5, et ne garde que des identifiants) ;
/// un trigger de la migration refuse UPDATE et DELETE (R2).
/// </summary>
internal sealed class AdminAuditEntryRecordConfiguration : IEntityTypeConfiguration<AdminAuditEntryRecord>
{
    public void Configure(EntityTypeBuilder<AdminAuditEntryRecord> builder)
    {
        var actions = string.Join(",", AdminAuditActions.All.Select(action => $"'{action}'"));
        builder.ToTable("admin_audit_entries", table => table.HasCheckConstraint("ck_admin_audit_entries_action", $"action IN ({actions})"));
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(e => e.ActorId).HasColumnType("uuid");
        builder.Property(e => e.Action).HasColumnType("text").IsRequired();
        builder.Property(e => e.TargetId).HasColumnType("text").IsRequired();
        builder.Property(e => e.Reason).HasColumnType("text").HasMaxLength(AdminAuditEntry.MaxReasonLength);
        builder.Property(e => e.OccurredAt).HasColumnType("timestamptz");

        builder.HasIndex(e => new { e.OccurredAt, e.Id }).IsDescending().HasDatabaseName("ix_admin_audit_entries_occurred");
        builder.HasIndex(e => new { e.Action, e.OccurredAt, e.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("ix_admin_audit_entries_action_occurred");
    }
}

internal sealed class AdminAuditChangeRecordConfiguration : IEntityTypeConfiguration<AdminAuditChangeRecord>
{
    public void Configure(EntityTypeBuilder<AdminAuditChangeRecord> builder)
    {
        builder.ToTable("admin_audit_changes");
        builder.HasKey(c => new { c.EntryId, c.Field });
        builder.Property(c => c.EntryId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.Field).HasColumnType("text").HasMaxLength(AdminAuditEntry.MaxFieldLength);
        builder.Property(c => c.Before).HasColumnType("text").HasMaxLength(AdminAuditEntry.MaxValueLength);
        builder.Property(c => c.After).HasColumnType("text").HasMaxLength(AdminAuditEntry.MaxValueLength);

        builder.HasOne<AdminAuditEntryRecord>().WithMany().HasForeignKey(c => c.EntryId).OnDelete(DeleteBehavior.Restrict);
    }
}