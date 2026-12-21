using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Shared.Outbox;

internal sealed class OutboxMessageRecordConfiguration : IEntityTypeConfiguration<OutboxMessageRecord>
{
    public void Configure(EntityTypeBuilder<OutboxMessageRecord> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(m => m.Type).HasColumnType("text").IsRequired();
        builder.Property(m => m.Payload).HasColumnType("jsonb").IsRequired();
        builder.Property(m => m.OccurredAt).HasColumnType("timestamptz");
        builder.Property(m => m.Attempts).HasColumnType("integer");
        builder.Property(m => m.NextAttemptAt).HasColumnType("timestamptz");
        builder.Property(m => m.ProcessedAt).HasColumnType("timestamptz");

        builder.HasIndex(m => m.NextAttemptAt).HasFilter("processed_at IS NULL").HasDatabaseName("ix_outbox_messages_pending");
        builder.HasIndex(m => m.ProcessedAt).HasFilter("processed_at IS NOT NULL").HasDatabaseName("ix_outbox_messages_processed");
    }
}