using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class OfferGridRecordConfiguration : IEntityTypeConfiguration<OfferGridRecord>
{
    public void Configure(EntityTypeBuilder<OfferGridRecord> builder)
    {
        builder.ToTable("offer_grids");
        builder.HasKey(g => g.OfferId);
        builder.Property(g => g.OfferId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(g => g.UserId).HasColumnType("uuid");
        builder.Property(g => g.SheetHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(g => g.Grid).HasColumnType("jsonb").IsRequired();
        builder.Property(g => g.ReadAt).HasColumnType("timestamptz");

        builder.HasIndex(g => g.UserId).HasDatabaseName("ix_offer_grids_user");
        builder.HasOne<JobOfferRecord>().WithOne().HasForeignKey<OfferGridRecord>(g => g.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(g => g.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Les deux tables de score ont la même forme ; elles partent avec leur CV.</summary>
internal abstract class CvAssessmentRecordConfiguration<TRecord, TCv>(string table, string cvColumn) : IEntityTypeConfiguration<TRecord>
    where TRecord : CvAssessmentRecord
    where TCv : class
{
    public void Configure(EntityTypeBuilder<TRecord> builder)
    {
        builder.ToTable(table);
        builder.HasKey(s => s.CvId);
        builder.Property(s => s.CvId).HasColumnName(cvColumn).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.JobId).HasColumnType("uuid");
        builder.Property(s => s.SourceHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(s => s.Result).HasColumnType("jsonb");
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");
        builder.Property(s => s.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(s => s.UserId).HasDatabaseName($"ix_{table}_user");
        builder.HasIndex(s => s.JobId).IsUnique().HasDatabaseName($"ux_{table}_job");
        builder.HasOne<TCv>().WithOne().HasForeignKey<TRecord>(s => s.CvId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(s => s.JobId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class TailoredCvScoreRecordConfiguration()
    : CvAssessmentRecordConfiguration<TailoredCvScoreRecord, TailoredCvRecord>("tailored_cv_scores", "tailored_cv_id");

internal sealed class GlobalCvScoreRecordConfiguration()
    : CvAssessmentRecordConfiguration<GlobalCvScoreRecord, GlobalCvRecord>("global_cv_scores", "global_cv_id");