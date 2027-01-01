using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobSearches.Persistence;

internal sealed class ObtainedPostingRecordConfiguration : IEntityTypeConfiguration<ObtainedPostingRecord>
{
    public void Configure(EntityTypeBuilder<ObtainedPostingRecord> builder)
    {
        builder.ToTable("obtained_postings");
        builder.HasKey(o => new { o.UserId, o.Fingerprint });
        builder.Property(o => o.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(o => o.Fingerprint).HasColumnType("text").HasMaxLength(64);
        builder.Property(o => o.ObtainedAt).HasColumnType("timestamptz");

        // Le ménage de nuit part des plus anciennes.
        builder.HasIndex(o => o.ObtainedAt).HasDatabaseName("ix_obtained_postings_obtained_at");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class EmptySearchRecordConfiguration : IEntityTypeConfiguration<EmptySearchRecord>
{
    public void Configure(EntityTypeBuilder<EmptySearchRecord> builder)
    {
        builder.ToTable("empty_searches");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.CountryCode).HasColumnType("text").HasMaxLength(2).IsRequired();
        builder.Property(s => s.Job).HasColumnType("text").HasMaxLength(EmptySearch.MaxText).IsRequired();
        builder.Property(s => s.Town).HasColumnType("text").HasMaxLength(EmptySearch.MaxText).IsRequired();
        builder.Property(s => s.SearchedOn).HasColumnType("date");

        builder.HasIndex(s => new { s.UserId, s.CountryCode, s.Job, s.Town, s.SearchedOn })
            .IsUnique().HasDatabaseName("ux_empty_searches_user_search_day");
        builder.HasIndex(s => s.SearchedOn).HasDatabaseName("ix_empty_searches_searched_on");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}