using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class OfferComparisonRecordConfiguration : IEntityTypeConfiguration<OfferComparisonRecord>
{
    public void Configure(EntityTypeBuilder<OfferComparisonRecord> builder)
    {
        builder.ToTable("offer_comparisons");
        builder.HasKey(c => c.OfferId);
        builder.Property(c => c.OfferId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.JobId).HasColumnType("uuid");
        builder.Property(c => c.SourceHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(c => c.Demands).HasColumnType("jsonb");
        builder.Property(c => c.RequestedAt).HasColumnType("timestamptz");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(c => c.UserId).HasDatabaseName("ix_offer_comparisons_user");
        builder.HasIndex(c => c.JobId).IsUnique().HasDatabaseName("ux_offer_comparisons_job");
        builder.HasOne<JobOfferRecord>().WithOne().HasForeignKey<OfferComparisonRecord>(c => c.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(c => c.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class OfferAnswerRecordConfiguration : IEntityTypeConfiguration<OfferAnswerRecord>
{
    public void Configure(EntityTypeBuilder<OfferAnswerRecord> builder)
    {
        builder.ToTable("offer_answers", table =>
            table.HasCheckConstraint("ck_offer_answers_level", "level IN ('often','some','never')"));
        builder.HasKey(a => new { a.OfferId, a.Demand });
        builder.Property(a => a.OfferId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(a => a.Demand).HasColumnType("text").HasMaxLength(60).ValueGeneratedNever();
        builder.Property(a => a.UserId).HasColumnType("uuid");
        builder.Property(a => a.Level).HasColumnType("text").HasMaxLength(5).IsRequired();
        builder.Property(a => a.Place).HasColumnType("text").HasMaxLength(120).IsRequired();
        builder.Property(a => a.Statement).HasColumnType("text").HasMaxLength(120).IsRequired();
        builder.Property(a => a.AnsweredAt).HasColumnType("timestamptz");

        builder.HasIndex(a => a.UserId).HasDatabaseName("ix_offer_answers_user");
        builder.HasOne<OfferComparisonRecord>().WithMany().HasForeignKey(a => a.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}