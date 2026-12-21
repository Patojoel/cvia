using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Billing.Persistence;

// Les clés étrangères vers users et countries sont le seul lien d'Infrastructure.Billing vers Identity (docs/domains.md).

internal sealed class CreditEntryRecordConfiguration : IEntityTypeConfiguration<CreditEntryRecord>
{
    public void Configure(EntityTypeBuilder<CreditEntryRecord> builder)
    {
        builder.ToTable("credit_entries", table =>
        {
            table.HasCheckConstraint("ck_credit_entries_kind", $"kind IN ('{BillingCodes.WelcomeBonus}')");
            table.HasCheckConstraint("ck_credit_entries_amount", "amount <> 0");
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(e => e.UserId).HasColumnType("uuid");
        builder.Property(e => e.Kind).HasColumnType("text").IsRequired();
        builder.Property(e => e.Amount).HasColumnType("integer");
        builder.Property(e => e.SourceId).HasColumnType("uuid");
        builder.Property(e => e.ExpiresAt).HasColumnType("timestamptz");
        builder.Property(e => e.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(e => new { e.UserId, e.CreatedAt }).IsDescending(false, true).HasDatabaseName("ix_credit_entries_user_created");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CreditBalanceRecordConfiguration : IEntityTypeConfiguration<CreditBalanceRecord>
{
    public void Configure(EntityTypeBuilder<CreditBalanceRecord> builder)
    {
        builder.ToTable("credit_balances", table => table.HasCheckConstraint("ck_credit_balances_available", "available >= 0"));
        builder.HasKey(b => b.UserId);
        builder.Property(b => b.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(b => b.Available).HasColumnType("integer");
        builder.Property(b => b.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CreditBalanceRecord>(b => b.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WelcomeBonusGrantRecordConfiguration : IEntityTypeConfiguration<WelcomeBonusGrantRecord>
{
    public void Configure(EntityTypeBuilder<WelcomeBonusGrantRecord> builder)
    {
        builder.ToTable("welcome_bonus_grants");
        builder.HasKey(g => g.PhoneNumberFingerprint);
        builder.Property(g => g.PhoneNumberFingerprint).HasColumnType("bytea").ValueGeneratedNever();
        builder.Property(g => g.GrantedAt).HasColumnType("timestamptz");
    }
}

internal sealed class BillingCountryRecordConfiguration : IEntityTypeConfiguration<BillingCountryRecord>
{
    public void Configure(EntityTypeBuilder<BillingCountryRecord> builder)
    {
        builder.ToTable("billing_countries", table => table.HasCheckConstraint("ck_billing_countries_welcome_bonus_credits", "welcome_bonus_credits >= 0"));
        builder.HasKey(c => c.CountryCode);
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.WelcomeBonusCredits).HasColumnType("integer");

        builder.HasOne<CountryRecord>().WithOne().HasForeignKey<BillingCountryRecord>(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Données de référence (décision du user 2026-12-21) : 5 crédits de bienvenue au Cameroun, seul pays ouvert.
        builder.HasData(new BillingCountryRecord { CountryCode = "CM", WelcomeBonusCredits = 5 });
    }
}