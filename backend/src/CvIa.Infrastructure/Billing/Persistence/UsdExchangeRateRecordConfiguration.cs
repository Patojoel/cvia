using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Billing.Persistence;

internal sealed class UsdExchangeRateRecordConfiguration : IEntityTypeConfiguration<UsdExchangeRateRecord>
{
    public void Configure(EntityTypeBuilder<UsdExchangeRateRecord> builder)
    {
        builder.ToTable("usd_exchange_rates", table =>
        {
            table.HasCheckConstraint("ck_usd_exchange_rates_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("ck_usd_exchange_rates_minor_per_usd", "minor_per_usd > 0");
        });
        builder.HasKey(r => r.Currency);
        builder.Property(r => r.Currency).HasColumnType("char(3)").ValueGeneratedNever();
        builder.Property(r => r.MinorPerUsd).HasColumnType("bigint");
        builder.Property(r => r.SetAt).HasColumnType("timestamptz");
        builder.Property(r => r.Version).HasColumnType("integer").IsConcurrencyToken();

        // Valeur de départ à régler par l'admin (T7), pour que le ratio coût sur revenu s'affiche dès la démo.
        builder.HasData(Rate("XAF", day: 25), Rate("XOF", day: 28));
    }

    private static UsdExchangeRateRecord Rate(string currency, int day) => new()
    {
        Currency = currency,
        MinorPerUsd = 600,
        SetAt = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero),
        Version = 0,
    };
}