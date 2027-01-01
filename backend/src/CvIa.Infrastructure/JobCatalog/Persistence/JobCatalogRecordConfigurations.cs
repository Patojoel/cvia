using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

// Aucune de ces tables n'a de user_id : ce sont des sites publics, pas des données d'un compte (docs/domains.md).

internal sealed class PreparedCountryRecordConfiguration : IEntityTypeConfiguration<PreparedCountryRecord>
{
    public void Configure(EntityTypeBuilder<PreparedCountryRecord> builder)
    {
        builder.ToTable(
            "prepared_countries", table => table.HasCheckConstraint("ck_prepared_countries_code", "country_code ~ '^[A-Z]{2}$'"));
        builder.HasKey(c => c.CountryCode);
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.Position).HasColumnType("smallint");
        builder.Property(c => c.ReadySince).HasColumnType("timestamptz");

        // UC-120 R1 : l'ordre des premiers pays. Aucune clé vers countries, où le Canada n'existe pas.
        builder.HasData(
            new PreparedCountryRecord { CountryCode = "CM", Position = 1 },
            new PreparedCountryRecord { CountryCode = "CA", Position = 2 },
            new PreparedCountryRecord { CountryCode = "CI", Position = 3 },
            new PreparedCountryRecord { CountryCode = "SN", Position = 4 });
    }
}

internal sealed class JobSourceRecordConfiguration : IEntityTypeConfiguration<JobSourceRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceRecord> builder)
    {
        builder.ToTable("job_sources");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(s => s.Name).HasColumnType("text").HasMaxLength(JobSource.MaxNameLength).IsRequired();
        builder.Property(s => s.Category).HasColumnType("text").HasMaxLength(JobSource.MaxCategoryLength).IsRequired();
        builder.Property(s => s.SiteUrl).HasColumnType("text").HasMaxLength(SiteAddress.MaxLength).IsRequired();
        builder.Property(s => s.SiteKey).HasColumnType("text").HasMaxLength(SiteAddress.MaxLength).IsRequired();
        builder.Property(s => s.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<PreparedCountryRecord>().WithMany().HasForeignKey(s => s.CountryCode).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.CountryCode, s.SiteKey }).IsUnique().HasDatabaseName("ux_job_sources_country_site");
    }
}

internal sealed class JobSourceAccessRecordConfiguration : IEntityTypeConfiguration<JobSourceAccessRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceAccessRecord> builder)
    {
        var modes = string.Join(",", SourceModes.All.Select(mode => $"'{mode}'"));
        builder.ToTable("job_source_accesses", table => table.HasCheckConstraint("ck_job_source_accesses_mode", $"mode IN ({modes})"));
        builder.HasKey(a => a.SourceId);
        builder.Property(a => a.SourceId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(a => a.ListUrl).HasColumnType("text").HasMaxLength(SiteAddress.MaxLength);
        builder.Property(a => a.Mode).HasColumnType("text");
        builder.Property(a => a.Platform).HasColumnType("text").HasMaxLength(JobSource.MaxPlatformLength);
        builder.Property(a => a.LinkFilter).HasColumnType("text").HasMaxLength(JobSource.MaxLinkFilterLength);
        builder.Property(a => a.RequestBody).HasColumnType("text").HasMaxLength(JobSource.MaxRequestBodyLength);
        builder.Property(a => a.Revision).HasColumnType("integer");

        builder.HasOne<JobSourceRecord>().WithOne().HasForeignKey<JobSourceAccessRecord>(a => a.SourceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobSourceRobotsRecordConfiguration : IEntityTypeConfiguration<JobSourceRobotsRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceRobotsRecord> builder)
    {
        var verdicts = string.Join(",", RobotsVerdicts.All.Select(verdict => $"'{verdict}'"));
        builder.ToTable(
            "job_source_robots", table => table.HasCheckConstraint("ck_job_source_robots_verdict", $"verdict IN ({verdicts})"));
        builder.HasKey(r => r.SourceId);
        builder.Property(r => r.SourceId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.CheckedUrl).HasColumnType("text").HasMaxLength(SiteAddress.MaxLength).IsRequired();
        builder.Property(r => r.Verdict).HasColumnType("text").IsRequired();
        builder.Property(r => r.DelaySeconds).HasColumnType("integer");
        builder.Property(r => r.CheckedAt).HasColumnType("timestamptz");

        builder.HasOne<JobSourceRecord>().WithOne().HasForeignKey<JobSourceRobotsRecord>(r => r.SourceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobSourceTermsRecordConfiguration : IEntityTypeConfiguration<JobSourceTermsRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceTermsRecord> builder)
    {
        var verdicts = string.Join(",", TermsVerdicts.All.Select(verdict => $"'{verdict}'"));
        builder.ToTable(
            "job_source_terms", table => table.HasCheckConstraint("ck_job_source_terms_verdict", $"verdict IN ({verdicts})"));
        builder.HasKey(t => t.SourceId);
        builder.Property(t => t.SourceId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(t => t.Verdict).HasColumnType("text").IsRequired();
        builder.Property(t => t.Note).HasColumnType("text").HasMaxLength(JobSource.MaxNoteLength).IsRequired();
        builder.Property(t => t.ReviewerName).HasColumnType("text").HasMaxLength(JobSource.MaxReviewerNameLength).IsRequired();
        builder.Property(t => t.ReviewedAt).HasColumnType("timestamptz");

        builder.HasOne<JobSourceRecord>().WithOne().HasForeignKey<JobSourceTermsRecord>(t => t.SourceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobSourceStateRecordConfiguration : IEntityTypeConfiguration<JobSourceStateRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceStateRecord> builder)
    {
        var steps = string.Join(",", SourceSteps.All.Select(step => $"'{step}'"));
        builder.ToTable("job_source_states", table =>
        {
            table.HasCheckConstraint("ck_job_source_states_step", $"step IN ({steps})");
            table.HasCheckConstraint("ck_job_source_states_reason", $"step <> '{SourceSteps.Discarded}' OR reason IS NOT NULL");
        });
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.SourceId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.Reason).HasColumnType("text").HasMaxLength(500);
        builder.Property(s => s.RequestedBy).HasColumnType("uuid");
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");

        builder.HasOne<JobSourceRecord>().WithMany().HasForeignKey(s => s.SourceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => new { s.SourceId, s.RequestedAt }).IsDescending(false, true).HasDatabaseName("ix_job_source_states_source");
    }
}

internal sealed class JobSourceCompletedStepRecordConfiguration : IEntityTypeConfiguration<JobSourceCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceCompletedStepRecord> builder)
    {
        builder.ToTable(
            "job_source_completed_steps",
            table => table.HasCheckConstraint("ck_job_source_completed_steps_outcome", "outcome IN ('confirmed','rejected')"));
        builder.HasKey(s => s.StateId);
        builder.Property(s => s.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.SourceId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<JobSourceStateRecord>().WithOne()
            .HasForeignKey<JobSourceCompletedStepRecord>(s => s.StateId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobSourceRecord>().WithMany().HasForeignKey(s => s.SourceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => new { s.SourceId, s.CompletedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_job_source_completed_steps_source");
    }
}

internal sealed class TradeRecordConfiguration : IEntityTypeConfiguration<TradeRecord>
{
    public void Configure(EntityTypeBuilder<TradeRecord> builder)
    {
        builder.ToTable("trades");
        builder.HasKey(t => t.Code);
        builder.Property(t => t.Code).HasColumnType("text").ValueGeneratedNever();
        builder.Property(t => t.NameFr).HasColumnType("text").IsRequired();
        builder.Property(t => t.NameEn).HasColumnType("text").IsRequired();
    }
}

internal sealed class TradeNameRecordConfiguration : IEntityTypeConfiguration<TradeNameRecord>
{
    public void Configure(EntityTypeBuilder<TradeNameRecord> builder)
    {
        builder.ToTable("trade_names", table => table.HasCheckConstraint("ck_trade_names_origin", "origin IN ('seed','ai')"));
        // La clé sert la recherche : un nom donne ses métiers par son début.
        builder.HasKey(n => new { n.NameKey, n.TradeCode });
        builder.Property(n => n.NameKey).HasColumnType("text");
        builder.Property(n => n.TradeCode).HasColumnType("text");
        builder.Property(n => n.Origin).HasColumnType("text").IsRequired();
        builder.Property(n => n.CreatedAt).HasColumnType("timestamptz");

        builder.HasOne<TradeRecord>().WithMany().HasForeignKey(n => n.TradeCode).OnDelete(DeleteBehavior.Cascade);
    }
}
internal sealed class JobSourceTrialRecordConfiguration : IEntityTypeConfiguration<JobSourceTrialRecord>
{
    public void Configure(EntityTypeBuilder<JobSourceTrialRecord> builder)
    {
        builder.ToTable("job_source_trials");
        builder.HasKey(t => t.JobId);
        builder.Property(t => t.JobId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(t => t.SourceId).HasColumnType("uuid");
        builder.Property(t => t.Revision).HasColumnType("integer");
        builder.Property(t => t.Preview).HasColumnType("jsonb");
        builder.Property(t => t.ReadCount).HasColumnType("smallint");
        builder.Property(t => t.RequestedAt).HasColumnType("timestamptz");

        builder.HasOne<AiJobRecord>().WithOne().HasForeignKey<JobSourceTrialRecord>(t => t.JobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobSourceRecord>().WithMany().HasForeignKey(t => t.SourceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => new { t.SourceId, t.RequestedAt }).IsDescending(false, true).HasDatabaseName("ix_job_source_trials_source");
    }
}