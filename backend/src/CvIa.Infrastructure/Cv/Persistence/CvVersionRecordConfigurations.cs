using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class TailoredCvVersionRecordConfiguration : IEntityTypeConfiguration<TailoredCvVersionRecord>
{
    public void Configure(EntityTypeBuilder<TailoredCvVersionRecord> builder)
    {
        builder.ToTable("tailored_cv_versions", table =>
            table.HasCheckConstraint("ck_tailored_cv_versions_reason", "reason IN ('generated','copied','edited','restored','updated')"));
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(v => v.TailoredCvId).HasColumnType("uuid");
        builder.Property(v => v.UserId).HasColumnType("uuid");
        builder.Property(v => v.Document).HasColumnType("jsonb").IsRequired();
        builder.Property(v => v.SchemaVersion).HasColumnType("integer");
        builder.Property(v => v.Reason).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(v => v.CreatedAt).HasColumnType("timestamptz");

        // UC-065 : la liste d'un CV, la plus récente en haut.
        builder.HasIndex(v => new { v.UserId, v.TailoredCvId, v.CreatedAt }).HasDatabaseName("ix_tailored_cv_versions_cv_created");
        builder.HasOne<TailoredCvRecord>().WithMany().HasForeignKey(v => v.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CoverLetterRecordConfiguration : IEntityTypeConfiguration<CoverLetterRecord>
{
    public void Configure(EntityTypeBuilder<CoverLetterRecord> builder)
    {
        builder.ToTable("cover_letters", table =>
            table.HasCheckConstraint("ck_cover_letters_tone", "tone IN ('formal','administrative','modern')"));
        builder.HasKey(l => l.TailoredCvId);
        builder.Property(l => l.TailoredCvId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(l => l.UserId).HasColumnType("uuid");
        builder.Property(l => l.JobId).HasColumnType("uuid");
        builder.Property(l => l.Tone).HasColumnType("text").HasMaxLength(20).IsRequired();
        builder.Property(l => l.Body).HasColumnType("text").HasMaxLength(5_000);
        builder.Property(l => l.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(l => l.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(l => l.UserId).HasDatabaseName("ix_cover_letters_user");
        builder.HasIndex(l => l.JobId).IsUnique().HasDatabaseName("ux_cover_letters_job");
        builder.HasOne<TailoredCvRecord>().WithOne().HasForeignKey<CoverLetterRecord>(l => l.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(l => l.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CoverLetterVersionRecordConfiguration : IEntityTypeConfiguration<CoverLetterVersionRecord>
{
    public void Configure(EntityTypeBuilder<CoverLetterVersionRecord> builder)
    {
        builder.ToTable("cover_letter_versions", table =>
        {
            table.HasCheckConstraint("ck_cover_letter_versions_reason", "reason IN ('generated','edited','restored')");
            table.HasCheckConstraint("ck_cover_letter_versions_tone", "tone IN ('formal','administrative','modern')");
        });
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(v => v.TailoredCvId).HasColumnType("uuid");
        builder.Property(v => v.UserId).HasColumnType("uuid");
        builder.Property(v => v.Body).HasColumnType("text").HasMaxLength(5_000).IsRequired();
        builder.Property(v => v.Tone).HasColumnType("text").HasMaxLength(20).IsRequired();
        builder.Property(v => v.Reason).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(v => v.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(v => new { v.UserId, v.TailoredCvId, v.CreatedAt }).HasDatabaseName("ix_cover_letter_versions_cv_created");
        builder.HasOne<CoverLetterRecord>().WithMany().HasForeignKey(v => v.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}