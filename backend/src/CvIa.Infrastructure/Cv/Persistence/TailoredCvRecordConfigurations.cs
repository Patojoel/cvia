using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class TailoredCvRecordConfiguration : IEntityTypeConfiguration<TailoredCvRecord>
{
    public void Configure(EntityTypeBuilder<TailoredCvRecord> builder)
    {
        builder.ToTable("tailored_cvs");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.OfferId).HasColumnType("uuid");
        builder.Property(c => c.JobId).HasColumnType("uuid");
        builder.Property(c => c.Title).HasColumnType("text").HasMaxLength(60).IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnType("timestamptz");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        // UC-061 R1 : la liste, la plus récente en haut.
        builder.HasIndex(c => new { c.UserId, c.CreatedAt }).HasDatabaseName("ix_tailored_cvs_user_created");
        builder.HasIndex(c => c.JobId).IsUnique().HasDatabaseName("ux_tailored_cvs_job");
        builder.HasIndex(c => c.OfferId).HasDatabaseName("ix_tailored_cvs_offer");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobOfferRecord>().WithMany().HasForeignKey(c => c.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(c => c.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TailoredCvContentRecordConfiguration : IEntityTypeConfiguration<TailoredCvContentRecord>
{
    public void Configure(EntityTypeBuilder<TailoredCvContentRecord> builder)
    {
        builder.ToTable("tailored_cv_contents", table =>
        {
            table.HasCheckConstraint("ck_tailored_cv_contents_language", "language IN ('fr','en')");
            table.HasCheckConstraint("ck_tailored_cv_contents_scores", "score_before BETWEEN 0 AND 100 AND score_after BETWEEN 0 AND 100");
        });
        builder.HasKey(c => c.TailoredCvId);
        builder.Property(c => c.TailoredCvId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.Document).HasColumnType("jsonb").IsRequired();
        builder.Property(c => c.SchemaVersion).HasColumnType("integer");
        builder.Property(c => c.Language).HasColumnType("text").HasMaxLength(2).IsRequired();
        builder.Property(c => c.ScoreBefore).HasColumnType("integer");
        builder.Property(c => c.ScoreAfter).HasColumnType("integer");

        builder.HasOne<TailoredCvRecord>().WithOne().HasForeignKey<TailoredCvContentRecord>(c => c.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TailoredCvCompletedStepRecordConfiguration : IEntityTypeConfiguration<TailoredCvCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<TailoredCvCompletedStepRecord> builder)
    {
        builder.ToTable("tailored_cv_completed_steps", table =>
            table.HasCheckConstraint("ck_tailored_cv_completed_steps_step", "step IN ('profile','experiences','skills')"));
        builder.HasKey(s => new { s.TailoredCvId, s.Step });
        builder.Property(s => s.TailoredCvId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.Step).HasColumnType("text").HasMaxLength(12).ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => s.UserId).HasDatabaseName("ix_tailored_cv_completed_steps_user");
        builder.HasOne<TailoredCvRecord>().WithMany().HasForeignKey(s => s.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TailoredCvSourceRecordConfiguration : IEntityTypeConfiguration<TailoredCvSourceRecord>
{
    public void Configure(EntityTypeBuilder<TailoredCvSourceRecord> builder)
    {
        builder.ToTable("tailored_cv_sources");
        builder.HasKey(s => s.TailoredCvId);
        builder.Property(s => s.TailoredCvId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Document).HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.SchemaVersion).HasColumnType("integer");
        builder.Property(s => s.Changes).HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => s.UserId).HasDatabaseName("ix_tailored_cv_sources_user");
        builder.HasOne<TailoredCvRecord>().WithOne().HasForeignKey<TailoredCvSourceRecord>(s => s.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}