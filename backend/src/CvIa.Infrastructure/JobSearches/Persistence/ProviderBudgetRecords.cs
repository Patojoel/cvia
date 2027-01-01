using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>UC-121 R10 : la dernière réponse du fournisseur, une ligne par fournisseur. Sans compte : rien d'un candidat.</summary>
internal sealed class ProviderBudgetRecord
{
    public string Provider { get; set; } = "";
    public long LimitUsdMicros { get; set; }
    public long UsedUsdMicros { get; set; }
    public DateTimeOffset RenewsAt { get; set; }
    public DateTimeOffset ReadAt { get; set; }
}

internal sealed class ProviderBudgetRecordConfiguration : IEntityTypeConfiguration<ProviderBudgetRecord>
{
    public void Configure(EntityTypeBuilder<ProviderBudgetRecord> builder)
    {
        builder.ToTable("provider_budgets", table => table.HasCheckConstraint(
            "ck_provider_budgets_amounts", "limit_usd_micros >= 0 AND used_usd_micros >= 0"));
        builder.HasKey(b => b.Provider);
        builder.Property(b => b.Provider).HasColumnType("text").HasMaxLength(20).ValueGeneratedNever();
        builder.Property(b => b.LimitUsdMicros).HasColumnType("bigint");
        builder.Property(b => b.UsedUsdMicros).HasColumnType("bigint");
        builder.Property(b => b.RenewsAt).HasColumnType("timestamptz");
        builder.Property(b => b.ReadAt).HasColumnType("timestamptz");
    }
}