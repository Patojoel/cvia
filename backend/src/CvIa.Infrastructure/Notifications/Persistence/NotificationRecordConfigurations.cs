using CvIa.Domain.Notifications;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Notifications.Persistence;

internal sealed class PushSubscriptionRecordConfiguration : IEntityTypeConfiguration<PushSubscriptionRecord>
{
    public void Configure(EntityTypeBuilder<PushSubscriptionRecord> builder)
    {
        builder.ToTable("push_subscriptions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Endpoint).HasColumnType("text").HasMaxLength(PushSubscription.MaxEndpointLength).IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => s.UserId).HasDatabaseName("ix_push_subscriptions_user");
        builder.HasIndex(s => s.Endpoint).IsUnique().HasDatabaseName("ux_push_subscriptions_endpoint");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DailyNoticeRecordConfiguration : IEntityTypeConfiguration<DailyNoticeRecord>
{
    public void Configure(EntityTypeBuilder<DailyNoticeRecord> builder)
    {
        builder.ToTable("daily_notices");
        builder.HasKey(n => new { n.UserId, n.Day });
        builder.Property(n => n.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(n => n.Day).HasColumnType("date").ValueGeneratedNever();
        builder.Property(n => n.Offers).HasColumnType("integer");
        builder.Property(n => n.Deadlines).HasColumnType("integer");
        builder.Property(n => n.RecordedAt).HasColumnType("timestamptz");

        builder.HasOne<UserRecord>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DeadlineReminderOptoutRecordConfiguration : IEntityTypeConfiguration<DeadlineReminderOptoutRecord>
{
    public void Configure(EntityTypeBuilder<DeadlineReminderOptoutRecord> builder)
    {
        builder.ToTable("deadline_reminder_optouts");
        builder.HasKey(o => o.UserId);
        builder.Property(o => o.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(o => o.CreatedAt).HasColumnType("timestamptz");

        builder.HasOne<UserRecord>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}