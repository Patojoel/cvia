using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Shared.Outbox;

internal sealed class ProcessedEventRecordConfiguration : IEntityTypeConfiguration<ProcessedEventRecord>
{
    public void Configure(EntityTypeBuilder<ProcessedEventRecord> builder)
    {
        builder.ToTable("processed_events");
        builder.HasKey(p => new { p.Consumer, p.EventId });
        builder.Property(p => p.Consumer).HasColumnType("text").ValueGeneratedNever();
        builder.Property(p => p.EventId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.ProcessedAt).HasColumnType("timestamptz");
    }
}