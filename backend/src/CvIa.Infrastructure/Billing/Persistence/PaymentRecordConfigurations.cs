using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Billing.Persistence;

internal sealed class PaymentMethodRecordConfiguration : IEntityTypeConfiguration<PaymentMethodRecord>
{
    public void Configure(EntityTypeBuilder<PaymentMethodRecord> builder)
    {
        builder.ToTable("payment_methods", table =>
            table.HasCheckConstraint("ck_payment_methods_method", $"method IN ({string.Join(", ", PaymentMethodCodes.All.Select(code => $"'{code}'"))})"));
        builder.HasKey(m => new { m.CountryCode, m.Method });
        builder.Property(m => m.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(m => m.Method).HasColumnType("text").ValueGeneratedNever();
        builder.Property(m => m.Provider).HasColumnType("text").IsRequired();
        builder.Property(m => m.Position).HasColumnType("smallint");
        builder.Property(m => m.IsOpen).HasColumnType("boolean").HasDefaultValue(true).ValueGeneratedNever();

        // Sert aussi d'index à la lecture : les moyens d'un pays triés par position (UC-023 R4).
        builder.HasIndex(m => new { m.CountryCode, m.Position }).IsUnique().HasDatabaseName("ux_payment_methods_country_position");
        builder.HasOne<BillingCountryRecord>().WithMany().HasForeignKey(m => m.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Cameroun (décision du user 2026-12-21, UC-023 Q4) : payé par Notch Pay (Q1, 2026-12-26).
        builder.HasData(
            new PaymentMethodRecord { CountryCode = "CM", Method = PaymentMethodCodes.MtnMomo, Provider = "notchpay", Position = 1, IsOpen = true },
            new PaymentMethodRecord { CountryCode = "CM", Method = PaymentMethodCodes.OrangeMoney, Provider = "notchpay", Position = 2, IsOpen = true });

        // UC-115 R2 : préparés et fermés, l'admin les ouvre quand Notch Pay les active.
        builder.HasData(
            Closed("CI", PaymentMethodCodes.OrangeMoney, 1),
            Closed("CI", PaymentMethodCodes.MtnMomo, 2),
            Closed("CI", PaymentMethodCodes.Wave, 3),
            Closed("CI", PaymentMethodCodes.MoovMoney, 4),
            Closed("SN", PaymentMethodCodes.OrangeMoney, 1),
            Closed("SN", PaymentMethodCodes.FreeMoney, 2),
            Closed("BJ", PaymentMethodCodes.MtnMomo, 1),
            Closed("BJ", PaymentMethodCodes.MoovMoney, 2),
            Closed("BF", PaymentMethodCodes.OrangeMoney, 1),
            Closed("BF", PaymentMethodCodes.MoovMoney, 2));
    }

    private static PaymentMethodRecord Closed(string countryCode, string method, short position) =>
        new() { CountryCode = countryCode, Method = method, Provider = "notchpay", Position = position, IsOpen = false };
}

internal sealed class PaymentRecordConfiguration : IEntityTypeConfiguration<PaymentRecord>
{
    public void Configure(EntityTypeBuilder<PaymentRecord> builder)
    {
        builder.ToTable("payments", table =>
        {
            table.HasCheckConstraint("ck_payments_credits", "credits > 0");
            table.HasCheckConstraint("ck_payments_amount_minor", "amount_minor > 0");
            table.HasCheckConstraint("ck_payments_currency", "currency ~ '^[A-Z]{3}$'");
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnType("uuid");
        builder.Property(p => p.PackId).HasColumnType("uuid");
        builder.Property(p => p.Credits).HasColumnType("integer");
        builder.Property(p => p.AmountMinor).HasColumnType("bigint");
        builder.Property(p => p.Currency).HasColumnType("char(3)").IsRequired();
        builder.Property(p => p.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(p => p.UserId).HasDatabaseName("ix_payments_user");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CreditPackRecord>().WithMany().HasForeignKey(p => p.PackId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentStateRecordConfiguration : IEntityTypeConfiguration<PaymentStateRecord>
{
    public const string PaidStep = "paid";

    public void Configure(EntityTypeBuilder<PaymentStateRecord> builder)
    {
        builder.ToTable("payment_states", table => table.HasCheckConstraint("ck_payment_states_step", $"step IN ('{PaidStep}')"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.PaymentId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");

        // Une seule intention « payé » par paiement.
        builder.HasIndex(s => new { s.PaymentId, s.Step }).IsUnique().HasDatabaseName("ux_payment_states_payment_step");
        // R6 : les paiements récents d'un compte.
        builder.HasIndex(s => new { s.UserId, s.RequestedAt }).IsDescending(false, true).HasDatabaseName("ix_payment_states_user_requested");
        // Relance : les paiements récents de tous les comptes.
        builder.HasIndex(s => s.RequestedAt).HasDatabaseName("ix_payment_states_requested");
        builder.HasOne<PaymentRecord>().WithMany().HasForeignKey(s => s.PaymentId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PaymentCollectionRecordConfiguration : IEntityTypeConfiguration<PaymentCollectionRecord>
{
    public void Configure(EntityTypeBuilder<PaymentCollectionRecord> builder)
    {
        builder.ToTable("payment_collections", table =>
        {
            table.HasCheckConstraint("ck_payment_collections_method", $"method IN ({string.Join(", ", PaymentMethodCodes.All.Select(code => $"'{code}'"))})");
            table.HasCheckConstraint("ck_payment_collections_idempotency_key", "idempotency_key ~ '^[A-Za-z0-9_-]{1,64}$'");
        });
        builder.HasKey(c => c.StateId);
        builder.Property(c => c.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnType("uuid");
        builder.Property(c => c.Provider).HasColumnType("text").IsRequired();
        builder.Property(c => c.Method).HasColumnType("text").IsRequired();
        builder.Property(c => c.IdempotencyKey).HasColumnType("text").IsRequired();

        // R7 : une clé par compte.
        builder.HasIndex(c => new { c.UserId, c.IdempotencyKey }).IsUnique().HasDatabaseName("ux_payment_collections_user_key");
        builder.HasOne<PaymentStateRecord>().WithOne().HasForeignKey<PaymentCollectionRecord>(c => c.StateId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PayerRequestRecordConfiguration : IEntityTypeConfiguration<PayerRequestRecord>
{
    public void Configure(EntityTypeBuilder<PayerRequestRecord> builder)
    {
        builder.ToTable("payer_requests", table =>
            table.HasCheckConstraint("ck_payer_requests_fingerprint", "octet_length(payer_fingerprint) = 32"));
        builder.HasKey(r => r.PaymentId);
        builder.Property(r => r.PaymentId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnType("uuid");
        builder.Property(r => r.PayerFingerprint).HasColumnType("bytea").IsRequired();
        builder.Property(r => r.RequestedAt).HasColumnType("timestamp with time zone");

        builder.HasIndex(r => new { r.PayerFingerprint, r.RequestedAt }).HasDatabaseName("ix_payer_requests_payer");
        builder.HasOne<PaymentRecord>().WithOne().HasForeignKey<PayerRequestRecord>(r => r.PaymentId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PaymentLaunchRecordConfiguration : IEntityTypeConfiguration<PaymentLaunchRecord>
{
    public void Configure(EntityTypeBuilder<PaymentLaunchRecord> builder)
    {
        builder.ToTable("payment_launches");
        // I1 : un seul lancement par intention.
        builder.HasKey(l => l.StateId);
        builder.Property(l => l.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(l => l.UserId).HasColumnType("uuid");
        builder.Property(l => l.Provider).HasColumnType("text").IsRequired();
        builder.Property(l => l.ProviderRef).HasColumnType("text").HasMaxLength(128).IsRequired();

        builder.HasIndex(l => new { l.Provider, l.ProviderRef }).IsUnique().HasDatabaseName("ux_payment_launches_provider_ref");
        builder.HasOne<PaymentCollectionRecord>().WithOne().HasForeignKey<PaymentLaunchRecord>(l => l.StateId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PaymentCompletedStepRecordConfiguration : IEntityTypeConfiguration<PaymentCompletedStepRecord>
{
    /// <summary>Une seule fin par paiement : la seconde de deux fins simultanées est rejouée (UC-023 R10).</summary>
    public const string OneEndingPerPayment = "pk_payment_completed_steps";

    public const string Confirmed = "confirmed";
    public const string Rejected = "rejected";

    public void Configure(EntityTypeBuilder<PaymentCompletedStepRecord> builder)
    {
        builder.ToTable("payment_completed_steps", table =>
        {
            table.HasCheckConstraint("ck_payment_completed_steps_step", $"step IN ('{PaymentStateRecordConfiguration.PaidStep}')");
            table.HasCheckConstraint("ck_payment_completed_steps_outcome", $"outcome IN ('{Confirmed}', '{Rejected}')");
        });
        // R10 : une seule fin par intention.
        builder.HasKey(s => s.StateId).HasName(OneEndingPerPayment);
        builder.Property(s => s.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.PaymentId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.CompletedBy).HasColumnType("text").HasMaxLength(64).IsRequired();
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<PaymentStateRecord>().WithOne().HasForeignKey<PaymentCompletedStepRecord>(s => s.StateId).OnDelete(DeleteBehavior.Cascade);
    }
}