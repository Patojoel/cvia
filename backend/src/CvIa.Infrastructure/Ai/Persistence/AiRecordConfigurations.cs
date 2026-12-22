using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Ai.Persistence;

internal sealed class AiJobRecordConfiguration : IEntityTypeConfiguration<AiJobRecord>
{
    public void Configure(EntityTypeBuilder<AiJobRecord> builder)
    {
        builder.ToTable("ai_jobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(j => j.UserId).HasColumnType("uuid");
        builder.Property(j => j.Kind).HasColumnType("text").IsRequired();
        builder.Property(j => j.ReservationId).HasColumnType("uuid");
        builder.Property(j => j.IdempotencyKey).HasColumnType("text").IsRequired();
        builder.Property(j => j.RequestedAt).HasColumnType("timestamptz");

        builder.HasIndex(j => new { j.UserId, j.IdempotencyKey }).IsUnique().HasDatabaseName("ux_ai_jobs_user_key");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(j => j.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiJobInputRecordConfiguration : IEntityTypeConfiguration<AiJobInputRecord>
{
    public void Configure(EntityTypeBuilder<AiJobInputRecord> builder)
    {
        builder.ToTable("ai_job_inputs");
        builder.HasKey(i => i.JobId);
        builder.Property(i => i.JobId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnType("uuid");
        builder.Property(i => i.ContentType).HasColumnType("text").IsRequired();
        builder.Property(i => i.Content).HasColumnType("bytea").IsRequired();

        builder.HasOne<AiJobRecord>().WithOne().HasForeignKey<AiJobInputRecord>(i => i.JobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiJobCompletedStepRecordConfiguration : IEntityTypeConfiguration<AiJobCompletedStepRecord>
{
    public const string Succeeded = "succeeded";
    public const string Failed = "failed";

    public void Configure(EntityTypeBuilder<AiJobCompletedStepRecord> builder)
    {
        builder.ToTable("ai_job_completed_steps", table =>
            table.HasCheckConstraint("ck_ai_job_completed_steps_outcome", $"outcome IN ('{Succeeded}', '{Failed}')"));
        builder.HasKey(s => s.JobId);
        builder.Property(s => s.JobId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.ErrorCode).HasColumnType("text");
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<AiJobRecord>().WithOne().HasForeignKey<AiJobCompletedStepRecord>(s => s.JobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}