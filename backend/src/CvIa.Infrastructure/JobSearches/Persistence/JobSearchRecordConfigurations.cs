using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobSearches.Persistence;

internal sealed class JobSearchRecordConfiguration : IEntityTypeConfiguration<JobSearchRecord>
{
    public void Configure(EntityTypeBuilder<JobSearchRecord> builder)
    {
        builder.ToTable("job_searches");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.JobId).HasColumnType("uuid");
        builder.Property(s => s.Query).HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.QueryHash).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => new { s.UserId, s.RequestedAt }).HasDatabaseName("ix_job_searches_user_requested");
        // Le budget du mois et l'effacement lisent toutes les recherches par date.
        builder.HasIndex(s => s.RequestedAt).HasDatabaseName("ix_job_searches_requested");
        builder.HasIndex(s => s.JobId).IsUnique().HasDatabaseName("ux_job_searches_job");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(s => s.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobSearchResultRecordConfiguration : IEntityTypeConfiguration<JobSearchResultRecord>
{
    public void Configure(EntityTypeBuilder<JobSearchResultRecord> builder)
    {
        builder.ToTable("job_search_results", table => table.HasCheckConstraint(
            "ck_job_search_results_level", $"level IN ('{OfferFitLevels.VeryClose}','{OfferFitLevels.Close}','{OfferFitLevels.Far}')"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnType("uuid");
        builder.Property(r => r.SearchId).HasColumnType("uuid");
        builder.Property(r => r.Position).HasColumnType("integer");
        builder.Property(r => r.Posting).HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.Level).HasColumnType("text").HasMaxLength(10);
        builder.Property(r => r.Reason).HasColumnType("text").HasMaxLength(OfferFitRules.MaxReason).IsRequired();

        builder.HasIndex(r => new { r.SearchId, r.Position }).IsUnique().HasDatabaseName("ux_job_search_results_search_position");
        builder.HasOne<JobSearchRecord>().WithMany().HasForeignKey(r => r.SearchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}