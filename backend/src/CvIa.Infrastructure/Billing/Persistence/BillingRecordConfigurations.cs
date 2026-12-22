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
            table.HasCheckConstraint(
                "ck_credit_entries_kind",
                $"kind IN ('{BillingCodes.WelcomeBonus}', '{BillingCodes.Purchase}', '{BillingCodes.Expiry}', '{BillingCodes.Debit}', '{BillingCodes.Refund}')");
            // UC-024 R3 : une échéance à 0 marque un lot traité dont tout avait servi.
            table.HasCheckConstraint("ck_credit_entries_amount", $"amount <> 0 OR kind = '{BillingCodes.Expiry}'");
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
        // Un mouvement par nature et par cause : un paiement crédite une fois (UC-023 R10), un lot n'expire qu'une fois (UC-024 R5),
        // une réservation ne débite et ne se rend qu'une fois (UC-025 R6).
        builder.HasIndex(e => new { e.Kind, e.SourceId }).IsUnique().HasFilter("source_id IS NOT NULL").HasDatabaseName("ux_credit_entries_kind_source");
        // UC-024 : la tâche cherche les lots offerts échus, tous comptes confondus.
        builder.HasIndex(e => e.ExpiresAt).HasFilter($"kind = '{BillingCodes.WelcomeBonus}'").HasDatabaseName("ix_credit_entries_welcome_expires");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CreditBalanceRecordConfiguration : IEntityTypeConfiguration<CreditBalanceRecord>
{
    public void Configure(EntityTypeBuilder<CreditBalanceRecord> builder)
    {
        builder.ToTable("credit_balances", table =>
        {
            table.HasCheckConstraint("ck_credit_balances_available", "available >= 0");
            table.HasCheckConstraint("ck_credit_balances_offered", "offered >= 0 AND offered <= available");
        });
        builder.HasKey(b => b.UserId);
        builder.Property(b => b.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(b => b.Available).HasColumnType("integer");
        builder.Property(b => b.Offered).HasColumnType("integer");
        builder.Property(b => b.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CreditBalanceRecord>(b => b.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CreditReservationRecordConfiguration : IEntityTypeConfiguration<CreditReservationRecord>
{
    public void Configure(EntityTypeBuilder<CreditReservationRecord> builder)
    {
        builder.ToTable("credit_reservations", table =>
        {
            table.HasCheckConstraint("ck_credit_reservations_credits", "credits > 0");
            table.HasCheckConstraint("ck_credit_reservations_offered_credits", "offered_credits >= 0 AND offered_credits <= credits");
        });
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnType("uuid");
        builder.Property(r => r.SourceId).HasColumnType("uuid");
        builder.Property(r => r.Credits).HasColumnType("integer");
        builder.Property(r => r.OfferedCredits).HasColumnType("integer");
        builder.Property(r => r.ReservedAt).HasColumnType("timestamptz");

        // UC-025 R7 : une réservation par tâche et par compte.
        builder.HasIndex(r => new { r.UserId, r.SourceId }).IsUnique().HasDatabaseName("ux_credit_reservations_user_source");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CreditReservationCompletedStepRecordConfiguration : IEntityTypeConfiguration<CreditReservationCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<CreditReservationCompletedStepRecord> builder)
    {
        builder.ToTable("credit_reservation_completed_steps", table =>
            table.HasCheckConstraint("ck_credit_reservation_completed_steps_outcome", $"outcome IN ('{BillingCodes.Debited}', '{BillingCodes.Refunded}')"));
        // UC-025 R6 : une seule fin par réservation.
        builder.HasKey(s => s.ReservationId);
        builder.Property(s => s.ReservationId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<CreditReservationRecord>().WithOne().HasForeignKey<CreditReservationCompletedStepRecord>(s => s.ReservationId).OnDelete(DeleteBehavior.Cascade);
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
        builder.ToTable("billing_countries", table =>
        {
            table.HasCheckConstraint("ck_billing_countries_welcome_bonus_credits", "welcome_bonus_credits >= 0");
            table.HasCheckConstraint("ck_billing_countries_currency", "currency ~ '^[A-Z]{3}$'");
        });
        builder.HasKey(c => c.CountryCode);
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.WelcomeBonusCredits).HasColumnType("integer");
        builder.Property(c => c.Currency).HasColumnType("char(3)").IsRequired();

        builder.HasOne<CountryRecord>().WithOne().HasForeignKey<BillingCountryRecord>(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Données de référence (décisions du user 2026-12-21) : 5 crédits de bienvenue au Cameroun, seul pays ouvert, prix en francs CFA (XAF).
        builder.HasData(new BillingCountryRecord { CountryCode = "CM", WelcomeBonusCredits = 5, Currency = "XAF" });
    }
}

internal sealed class CreditPackRecordConfiguration : IEntityTypeConfiguration<CreditPackRecord>
{
    public void Configure(EntityTypeBuilder<CreditPackRecord> builder)
    {
        builder.ToTable("credit_packs", table =>
        {
            table.HasCheckConstraint("ck_credit_packs_credits", "credits > 0");
            table.HasCheckConstraint("ck_credit_packs_price_minor", "price_minor > 0");
            table.HasCheckConstraint("ck_credit_packs_code", "code ~ '^[a-z][a-z0-9_]{0,31}$'");
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(p => p.Code).HasColumnType("text").IsRequired();
        builder.Property(p => p.Credits).HasColumnType("integer");
        builder.Property(p => p.PriceMinor).HasColumnType("bigint");
        builder.Property(p => p.Position).HasColumnType("smallint");
        builder.Property(p => p.IsFeatured).HasColumnType("boolean");

        builder.HasIndex(p => new { p.CountryCode, p.Code }).IsUnique().HasDatabaseName("ux_credit_packs_country_code");
        // Sert aussi d'index à la lecture : les packs d'un pays triés par position (UC-022 R4).
        builder.HasIndex(p => new { p.CountryCode, p.Position }).IsUnique().HasDatabaseName("ux_credit_packs_country_position");
        // Au plus un pack « le plus choisi » par pays (UC-022 R3).
        builder.HasIndex(p => p.CountryCode).IsUnique().HasFilter("is_featured").HasDatabaseName("ux_credit_packs_featured");
        builder.HasOne<BillingCountryRecord>().WithMany().HasForeignKey(p => p.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Packs du Cameroun (décision du user 2026-12-21, UC-022 Q1) ; ids fixes pour une migration stable.
        builder.HasData(
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000001"), CountryCode = "CM", Code = "discovery", Credits = 10, PriceMinor = 1_000, Position = 1, IsFeatured = false },
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000002"), CountryCode = "CM", Code = "standard", Credits = 30, PriceMinor = 2_500, Position = 2, IsFeatured = true },
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000003"), CountryCode = "CM", Code = "pro", Credits = 70, PriceMinor = 5_000, Position = 3, IsFeatured = false });
    }
}