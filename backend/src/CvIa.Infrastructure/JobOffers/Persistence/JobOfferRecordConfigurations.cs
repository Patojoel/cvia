using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobOffers.Persistence;

internal sealed class JobOfferRecordConfiguration : IEntityTypeConfiguration<JobOfferRecord>
{
    public void Configure(EntityTypeBuilder<JobOfferRecord> builder)
    {
        builder.ToTable("job_offers", table => table.HasCheckConstraint("ck_job_offers_source", "source IN ('text','image','link','search')"));
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(o => o.UserId).HasColumnType("uuid");
        builder.Property(o => o.Source).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(o => o.JobId).HasColumnType("uuid");
        builder.Property(o => o.CreatedAt).HasColumnType("timestamptz");
        builder.Property(o => o.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(o => new { o.UserId, o.CreatedAt }).HasDatabaseName("ix_job_offers_user_created");
        builder.HasIndex(o => o.JobId).IsUnique().HasDatabaseName("ux_job_offers_job");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(o => o.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobOfferSheetRecordConfiguration : IEntityTypeConfiguration<JobOfferSheetRecord>
{
    public void Configure(EntityTypeBuilder<JobOfferSheetRecord> builder)
    {
        builder.ToTable("job_offer_sheets", table => table.HasCheckConstraint("ck_job_offer_sheets_language", "language IN ('fr','en')"));
        builder.HasKey(s => s.OfferId);
        builder.Property(s => s.OfferId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Sheet).HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.Language).HasColumnType("text").HasMaxLength(2).IsRequired();
        builder.Property(s => s.UpdatedAt).HasColumnType("timestamptz");

        builder.HasOne<JobOfferRecord>().WithOne().HasForeignKey<JobOfferSheetRecord>(s => s.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
internal sealed class JobOfferLinkReadingRecordConfiguration : IEntityTypeConfiguration<JobOfferLinkReadingRecord>
{
    public void Configure(EntityTypeBuilder<JobOfferLinkReadingRecord> builder)
    {
        builder.ToTable("job_offer_link_readings", table => table.HasCheckConstraint("ck_job_offer_link_readings_language", "language IN ('fr','en')"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.UrlHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(r => r.Url).HasColumnType("text").HasMaxLength(2048).IsRequired();
        builder.Property(r => r.Sheet).HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.Language).HasColumnType("text").HasMaxLength(2).IsRequired();
        builder.Property(r => r.ReadAt).HasColumnType("timestamptz");

        builder.HasIndex(r => r.UrlHash).IsUnique().HasDatabaseName("ux_job_offer_link_readings_url_hash");
    }
}