using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class GlobalCvRecordConfiguration : IEntityTypeConfiguration<GlobalCvRecord>
{
    public void Configure(EntityTypeBuilder<GlobalCvRecord> builder)
    {
        builder.ToTable("global_cvs");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(c => c.SchemaVersion).HasColumnType("integer");
        builder.Property(c => c.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        // R1 : un seul CV global par compte, garanti par la base même sous deux requêtes simultanées.
        builder.HasIndex(c => c.UserId).IsUnique().HasDatabaseName("ux_global_cvs_user");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CvDraftRecordConfiguration : IEntityTypeConfiguration<CvDraftRecord>
{
    public void Configure(EntityTypeBuilder<CvDraftRecord> builder)
    {
        builder.ToTable("cv_drafts");
        builder.HasKey(d => d.UserId);
        builder.Property(d => d.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(d => d.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(d => d.Step).HasColumnType("text").IsRequired();
        builder.Property(d => d.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(d => d.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CvDraftRecord>(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CvImportRecordConfiguration : IEntityTypeConfiguration<CvImportRecord>
{
    public void Configure(EntityTypeBuilder<CvImportRecord> builder)
    {
        builder.ToTable("cv_imports");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnType("uuid");
        builder.Property(i => i.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(i => i.SchemaVersion).HasColumnType("integer");
        builder.Property(i => i.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(i => i.UserId).HasDatabaseName("ix_cv_imports_user");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
internal sealed class CvImprovementRecordConfiguration : IEntityTypeConfiguration<CvImprovementRecord>
{
    public void Configure(EntityTypeBuilder<CvImprovementRecord> builder)
    {
        builder.ToTable("cv_improvements");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnType("uuid");
        builder.Property(i => i.Sections).HasColumnType("text").HasMaxLength(100).IsRequired();
        builder.Property(i => i.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(i => i.SchemaVersion).HasColumnType("integer");
        builder.Property(i => i.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(i => i.UserId).HasDatabaseName("ix_cv_improvements_user");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}