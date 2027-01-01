using CvIa.Domain.JobCatalog;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

// Aucune de ces tables n'a de user_id : des pages et des annonces publiques (docs/domains.md).

internal static class SqlList
{
    public static string Of(IEnumerable<string> values) => string.Join(",", values.Select(value => $"'{value}'"));
}

internal sealed class SourceReadingRecordConfiguration : IEntityTypeConfiguration<SourceReadingRecord>
{
    public void Configure(EntityTypeBuilder<SourceReadingRecord> builder)
    {
        builder.ToTable("source_readings");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.SourceId).HasColumnType("uuid");
        builder.Property(r => r.Night).HasColumnType("date");
        builder.Property(r => r.RequestedAt).HasColumnType("timestamptz");

        builder.HasOne<JobSourceRecord>().WithMany().HasForeignKey(r => r.SourceId).OnDelete(DeleteBehavior.Cascade);
        // Le second filet après le verrou : une lecture par source et par nuit.
        builder.HasIndex(r => new { r.SourceId, r.Night }).IsUnique().HasDatabaseName("ux_source_readings_source_night");
        builder.HasIndex(r => r.Night).HasDatabaseName("ix_source_readings_night");
    }
}

internal sealed class SourceReadingCompletedStepRecordConfiguration : IEntityTypeConfiguration<SourceReadingCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<SourceReadingCompletedStepRecord> builder)
    {
        builder.ToTable("source_reading_completed_steps", table => table.HasCheckConstraint(
            "ck_source_reading_completed_steps_outcome", $"outcome IN ({SqlList.Of(ReadingOutcomes.All)})"));
        builder.HasKey(s => s.ReadingId);
        builder.Property(s => s.ReadingId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.Reason).HasColumnType("text").HasMaxLength(50);
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<SourceReadingRecord>().WithOne()
            .HasForeignKey<SourceReadingCompletedStepRecord>(s => s.ReadingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SourceReadingCountRecordConfiguration : IEntityTypeConfiguration<SourceReadingCountRecord>
{
    public void Configure(EntityTypeBuilder<SourceReadingCountRecord> builder)
    {
        builder.ToTable("source_reading_counts", table =>
        {
            table.HasCheckConstraint("ck_source_reading_counts_kind", $"kind IN ({SqlList.Of(ReadingCounts.All)})");
            table.HasCheckConstraint("ck_source_reading_counts_number", "number >= 0");
        });
        builder.HasKey(c => new { c.ReadingId, c.Kind });
        builder.Property(c => c.ReadingId).HasColumnType("uuid");
        builder.Property(c => c.Kind).HasColumnType("text");
        builder.Property(c => c.Number).HasColumnType("integer");

        builder.HasOne<SourceReadingRecord>().WithMany().HasForeignKey(c => c.ReadingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SourcePageRecordConfiguration : IEntityTypeConfiguration<SourcePageRecord>
{
    public void Configure(EntityTypeBuilder<SourcePageRecord> builder)
    {
        builder.ToTable("source_pages", table => table.HasCheckConstraint("ck_source_pages_url", "char_length(url) <= 1000"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.SourceId).HasColumnType("uuid");
        builder.Property(p => p.Url).HasColumnType("text").HasMaxLength(1_000).IsRequired();
        builder.Property(p => p.ListHash).HasColumnType("text").IsRequired();
        builder.Property(p => p.ListedOn).HasColumnType("date");
        builder.Property(p => p.FirstSeenOn).HasColumnType("date");
        builder.Property(p => p.LastSeenOn).HasColumnType("date");

        builder.HasOne<JobSourceRecord>().WithMany().HasForeignKey(p => p.SourceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => new { p.SourceId, p.Url }).IsUnique().HasDatabaseName("ux_source_pages_source_url");
        // UC-121 R12 : retrouver la page d'une offre déjà reçue du fournisseur.
        builder.HasIndex(p => p.Url).HasDatabaseName("ix_source_pages_url");
    }
}

internal sealed class SourcePageReadingRecordConfiguration : IEntityTypeConfiguration<SourcePageReadingRecord>
{
    public void Configure(EntityTypeBuilder<SourcePageReadingRecord> builder)
    {
        builder.ToTable("source_page_readings", table => table.HasCheckConstraint(
            "ck_source_page_readings_outcome", $"outcome IN ({SqlList.Of(PageOutcomes.All)})"));
        builder.HasKey(r => new { r.PageId, r.Night });
        builder.Property(r => r.PageId).HasColumnType("uuid");
        builder.Property(r => r.Night).HasColumnType("date");
        builder.Property(r => r.ListHash).HasColumnType("text").IsRequired();
        builder.Property(r => r.ContentHash).HasColumnType("text");
        builder.Property(r => r.Outcome).HasColumnType("text").IsRequired();
        builder.Property(r => r.Reason).HasColumnType("text").HasMaxLength(50);
        builder.Property(r => r.PostingId).HasColumnType("uuid");

        builder.HasOne<SourcePageRecord>().WithMany().HasForeignKey(r => r.PageId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobPostingRecord>().WithMany().HasForeignKey(r => r.PostingId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(r => r.PostingId).HasDatabaseName("ix_source_page_readings_posting");
    }
}

internal sealed class JobPostingRecordConfiguration : IEntityTypeConfiguration<JobPostingRecord>
{
    public void Configure(EntityTypeBuilder<JobPostingRecord> builder)
    {
        builder.ToTable("job_postings");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(p => p.IsRemote).HasColumnType("boolean");
        builder.Property(p => p.ResidentsOnly).HasColumnType("boolean");
        builder.Property(p => p.SearchWords).HasColumnType("text[]").IsRequired();
        builder.Property(p => p.PostedOn).HasColumnType("date");
        builder.Property(p => p.VisibleUntil).HasColumnType("date");

        // Les requêtes du compte et de la liste (UC-121) : les mots, le pays et la date, le dernier jour.
        builder.HasIndex(p => p.SearchWords).HasMethod("gin").HasDatabaseName("ix_job_postings_words");
        builder.HasIndex(p => new { p.CountryCode, p.PostedOn })
            .IsDescending(false, true)
            .HasNullSortOrder(NullSortOrder.NullsLast, NullSortOrder.NullsLast)
            .HasDatabaseName("ix_job_postings_country_posted");
        builder.HasIndex(p => p.VisibleUntil).HasDatabaseName("ix_job_postings_visible_until");
        // « Partout » : tous les pays, donc ni le pays ni les mots ne suffisent toujours ; les annonces à distance sont peu nombreuses.
        builder.HasIndex(p => p.PostedOn)
            .HasFilter("is_remote")
            .IsDescending()
            .HasNullSortOrder(NullSortOrder.NullsLast)
            .HasDatabaseName("ix_job_postings_remote");
    }
}

internal sealed class JobPostingContentRecordConfiguration : IEntityTypeConfiguration<JobPostingContentRecord>
{
    public void Configure(EntityTypeBuilder<JobPostingContentRecord> builder)
    {
        builder.ToTable("job_posting_contents");
        builder.HasKey(c => c.PostingId);
        builder.Property(c => c.PostingId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.Sheet).HasColumnType("jsonb").IsRequired();
        builder.Property(c => c.Body).HasColumnType("text").IsRequired();
        builder.Property(c => c.Salary).HasColumnType("text");
        builder.Property(c => c.AddedOn).HasColumnType("date");

        builder.HasOne<JobPostingRecord>().WithOne()
            .HasForeignKey<JobPostingContentRecord>(c => c.PostingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.AddedOn).HasDatabaseName("ix_job_posting_contents_added_on");
    }
}

internal sealed class JobPostingContactRecordConfiguration : IEntityTypeConfiguration<JobPostingContactRecord>
{
    public void Configure(EntityTypeBuilder<JobPostingContactRecord> builder)
    {
        builder.ToTable("job_posting_contacts");
        builder.HasKey(c => c.PostingId);
        builder.Property(c => c.PostingId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.Email).HasColumnType("text");
        builder.Property(c => c.Phone).HasColumnType("text");

        builder.HasOne<JobPostingRecord>().WithOne()
            .HasForeignKey<JobPostingContactRecord>(c => c.PostingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobPostingFingerprintRecordConfiguration : IEntityTypeConfiguration<JobPostingFingerprintRecord>
{
    public void Configure(EntityTypeBuilder<JobPostingFingerprintRecord> builder)
    {
        builder.ToTable("job_posting_fingerprints");
        builder.HasKey(f => f.Fingerprint);
        builder.Property(f => f.Fingerprint).HasColumnType("text").ValueGeneratedNever();
        builder.Property(f => f.PostingId).HasColumnType("uuid");

        builder.HasOne<JobPostingRecord>().WithMany().HasForeignKey(f => f.PostingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(f => f.PostingId).HasDatabaseName("ix_job_posting_fingerprints_posting");
    }
}

internal sealed class RemovedPostingRecordConfiguration : IEntityTypeConfiguration<RemovedPostingRecord>
{
    public void Configure(EntityTypeBuilder<RemovedPostingRecord> builder)
    {
        builder.ToTable("removed_postings");
        builder.HasKey(r => r.Fingerprint);
        builder.Property(r => r.Fingerprint).HasColumnType("text").ValueGeneratedNever();
        builder.Property(r => r.RemovedAt).HasColumnType("timestamptz");
    }
}