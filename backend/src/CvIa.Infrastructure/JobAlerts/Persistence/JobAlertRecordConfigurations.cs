using CvIa.Domain.Cv;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobAlerts.Persistence;

internal sealed class JobAlertRecordConfiguration : IEntityTypeConfiguration<JobAlertRecord>
{
    public void Configure(EntityTypeBuilder<JobAlertRecord> builder)
    {
        builder.ToTable("job_alerts", table =>
        {
            table.HasCheckConstraint("ck_job_alerts_contract_type", "contract_type IN ('','cdi','cdd','internship','freelance','temporary')");
            table.HasCheckConstraint("ck_job_alerts_min_level", $"min_level IN ('{OfferFitLevels.VeryClose}','{OfferFitLevels.Close}')");
        });
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(a => a.UserId).HasColumnType("uuid");
        builder.Property(a => a.Job).HasColumnType("text").HasMaxLength(100).IsRequired();
        builder.Property(a => a.Town).HasColumnType("text").HasMaxLength(80).IsRequired();
        builder.Property(a => a.ContractType).HasColumnType("text").HasMaxLength(20).IsRequired();
        builder.Property(a => a.MinLevel).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(a => a.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(a => a.UserId).HasDatabaseName("ix_job_alerts_user");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobAlertOfferRecordConfiguration : IEntityTypeConfiguration<JobAlertOfferRecord>
{
    public void Configure(EntityTypeBuilder<JobAlertOfferRecord> builder)
    {
        builder.ToTable("job_alert_offers", table => table.HasCheckConstraint(
            "ck_job_alert_offers_level", $"level IN ('{OfferFitLevels.VeryClose}','{OfferFitLevels.Close}','{OfferFitLevels.Far}')"));
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(o => o.UserId).HasColumnType("uuid");
        builder.Property(o => o.AlertId).HasColumnType("uuid");
        builder.Property(o => o.Posting).HasColumnType("jsonb").IsRequired();
        builder.Property(o => o.UrlHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(o => o.Level).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(o => o.FoundAt).HasColumnType("timestamptz");

        builder.HasIndex(o => new { o.UserId, o.UrlHash }).IsUnique().HasDatabaseName("ux_job_alert_offers_user_url");
        builder.HasIndex(o => new { o.UserId, o.FoundAt }).HasDatabaseName("ix_job_alert_offers_user_found");
        builder.HasIndex(o => o.AlertId).HasDatabaseName("ix_job_alert_offers_alert");
        // L'effacement après 30 jours lit toutes les offres par date.
        builder.HasIndex(o => o.FoundAt).HasDatabaseName("ix_job_alert_offers_found");
        builder.HasOne<JobAlertRecord>().WithMany().HasForeignKey(o => o.AlertId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AlertSearchRecordConfiguration : IEntityTypeConfiguration<AlertSearchRecord>
{
    public void Configure(EntityTypeBuilder<AlertSearchRecord> builder)
    {
        builder.ToTable("alert_searches");
        builder.HasKey(s => s.QueryHash);
        builder.Property(s => s.QueryHash).HasColumnType("text").HasMaxLength(64).ValueGeneratedNever();
        builder.Property(s => s.Postings).HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.SearchedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => s.SearchedAt).HasDatabaseName("ix_alert_searches_searched");
    }
}