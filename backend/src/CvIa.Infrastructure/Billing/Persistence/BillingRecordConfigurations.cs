using CvIa.Domain.Billing;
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
                $"kind IN ('{BillingCodes.WelcomeBonus}', '{BillingCodes.ReferralBonus}', '{BillingCodes.Purchase}', '{BillingCodes.Expiry}', '{BillingCodes.Debit}', '{BillingCodes.Refund}', '{BillingCodes.Adjustment}')");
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
        // UC-024 : la tâche cherche les lots offerts échus (bienvenue, parrainage, geste commercial), tous comptes confondus.
        builder.HasIndex(e => e.ExpiresAt).HasFilter("expires_at IS NOT NULL").HasDatabaseName("ix_credit_entries_offered_expires");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CreditAdjustmentRecordConfiguration : IEntityTypeConfiguration<CreditAdjustmentRecord>
{
    public void Configure(EntityTypeBuilder<CreditAdjustmentRecord> builder)
    {
        var reasons = string.Join(", ", Enum.GetValues<CreditAdjustmentReason>().Select(r => $"'{CreditAdjustmentReasons.Code(r)}'"));
        builder.ToTable("credit_adjustments", table => table.HasCheckConstraint("ck_credit_adjustments_reason", $"reason IN ({reasons})"));
        builder.HasKey(a => a.EntryId);
        builder.Property(a => a.EntryId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(a => a.UserId).HasColumnType("uuid");
        builder.Property(a => a.AdminId).HasColumnType("uuid");
        builder.Property(a => a.Reason).HasColumnType("text").IsRequired();
        builder.Property(a => a.IdempotencyKey).HasColumnType("text").IsRequired();

        // RC4 : une clé d'envoi par admin. Pas de clé étrangère sur l'admin : sa purge ne touche pas le compte corrigé.
        builder.HasIndex(a => new { a.AdminId, a.IdempotencyKey }).IsUnique().HasDatabaseName("ux_credit_adjustments_admin_key");
        builder.HasOne<CreditEntryRecord>().WithOne().HasForeignKey<CreditAdjustmentRecord>(a => a.EntryId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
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

        // Les crédits dépensés d'un mois, lus par l'administration sans parcourir toute l'histoire.
        builder.HasIndex(s => s.CompletedAt).HasDatabaseName("ix_credit_reservation_completed_steps_completed_at");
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
            table.HasCheckConstraint("ck_billing_countries_welcome_bonus_credits", "welcome_bonus_credits BETWEEN 0 AND 20");
            table.HasCheckConstraint("ck_billing_countries_currency", "currency ~ '^[A-Z]{3}$'");
        });
        builder.HasKey(c => c.CountryCode);
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.WelcomeBonusCredits).HasColumnType("integer");
        builder.Property(c => c.Currency).HasColumnType("char(3)").IsRequired();
        builder.Property(c => c.FeaturedPackId).HasColumnType("uuid");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        // Un pays ne met en avant que l'un de ses packs : la clé composée interdit celui d'un autre pays.
        builder.HasOne<CreditPackRecord>().WithMany()
            .HasForeignKey(c => new { c.CountryCode, c.FeaturedPackId })
            .HasPrincipalKey(p => new { p.CountryCode, p.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CountryRecord>().WithOne().HasForeignKey<BillingCountryRecord>(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Données de référence (décisions du user 2026-12-21) : 5 crédits de bienvenue au Cameroun, seul pays ouvert, prix en francs CFA (XAF).
        builder.HasData(new BillingCountryRecord { CountryCode = "CM", WelcomeBonusCredits = 5, Currency = "XAF" });

        // UC-115 : les pays préparés, en francs CFA d'Afrique de l'Ouest (même valeur que le XAF).
        builder.HasData(CreditPackRecordConfiguration.PreparedCountries.Select(code =>
            new BillingCountryRecord { CountryCode = code, WelcomeBonusCredits = 5, Currency = "XOF" }));
    }
}

internal sealed class CreditPackRecordConfiguration : IEntityTypeConfiguration<CreditPackRecord>
{
    /// <summary>UC-115 : leur rang fait l'id de leurs packs ; un nouveau pays s'ajoute à la fin.</summary>
    public static readonly string[] PreparedCountries = ["CI", "SN", "BJ", "BF"];

    public void Configure(EntityTypeBuilder<CreditPackRecord> builder)
    {
        builder.ToTable("credit_packs", table =>
        {
            table.HasCheckConstraint("ck_credit_packs_credits", "credits BETWEEN 1 AND 1000");
            table.HasCheckConstraint("ck_credit_packs_price_minor", "price_minor > 0");
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(p => p.Credits).HasColumnType("integer");
        builder.Property(p => p.PriceMinor).HasColumnType("bigint");
        builder.Property(p => p.Position).HasColumnType("smallint");
        builder.Property(p => p.IsOnSale).HasColumnType("boolean");

        // Cible de la clé composée du pack mis en avant.
        builder.HasAlternateKey(p => new { p.CountryCode, p.Id });
        // La lecture : les packs d'un pays triés par position (UC-022 R4). Non unique : l'agrégat renumérote les positions.
        builder.HasIndex(p => new { p.CountryCode, p.Position }).HasDatabaseName("ix_credit_packs_country_position");
        builder.HasOne<BillingCountryRecord>().WithMany().HasForeignKey(p => p.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Packs du Cameroun (décision du user 2026-12-21, UC-022 Q1) ; ids fixes. Leurs noms et le pack mis en avant sont posés par la
        // migration AdminPacksAndMethods.
        builder.HasData(
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000001"), CountryCode = "CM", Credits = 10, PriceMinor = 1_000, Position = 1, IsOnSale = true },
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000002"), CountryCode = "CM", Credits = 30, PriceMinor = 2_500, Position = 2, IsOnSale = true },
            new CreditPackRecord { Id = Guid.Parse("0193f2c0-0000-7000-8000-000000000003"), CountryCode = "CM", Credits = 70, PriceMinor = 5_000, Position = 3, IsOnSale = true });

        // UC-115 : les mêmes packs aux mêmes prix ; noms et pack mis en avant posés par la migration PreparedCfaCountries.
        builder.HasData(PreparedCountries.SelectMany((code, i) => new[]
        {
            Prepared(code, i, position: 1, credits: 10, priceMinor: 1_000),
            Prepared(code, i, position: 2, credits: 30, priceMinor: 2_500),
            Prepared(code, i, position: 3, credits: 70, priceMinor: 5_000),
        }));
    }

    private static CreditPackRecord Prepared(string countryCode, int rank, short position, int credits, long priceMinor) => new()
    {
        Id = Guid.Parse($"0193f2c0-0000-7000-8000-00000000{rank + 1:00}{position:00}"),
        CountryCode = countryCode,
        Credits = credits,
        PriceMinor = priceMinor,
        Position = position,
        IsOnSale = true,
    };
}

internal sealed class CreditPackNameRecordConfiguration : IEntityTypeConfiguration<CreditPackNameRecord>
{
    public void Configure(EntityTypeBuilder<CreditPackNameRecord> builder)
    {
        builder.ToTable("credit_pack_names", table =>
        {
            table.HasCheckConstraint("ck_credit_pack_names_language", "language IN ('fr','en')");
            table.HasCheckConstraint("ck_credit_pack_names_name", "char_length(name) BETWEEN 1 AND 40");
        });
        builder.HasKey(n => new { n.PackId, n.Language });
        builder.Property(n => n.PackId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(n => n.Language).HasColumnType("text");
        builder.Property(n => n.Name).HasColumnType("text").IsRequired();

        builder.HasOne<CreditPackRecord>().WithMany().HasForeignKey(n => n.PackId).OnDelete(DeleteBehavior.Cascade);
    }
}