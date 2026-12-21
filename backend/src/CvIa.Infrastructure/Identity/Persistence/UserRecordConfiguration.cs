using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class UserRecordConfiguration : IEntityTypeConfiguration<UserRecord>
{
    public void Configure(EntityTypeBuilder<UserRecord> builder)
    {
        builder.ToTable("users", table => table.HasCheckConstraint("ck_users_ui_language", "ui_language IN ('fr','en')"));
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(u => u.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(u => u.UiLanguage).HasColumnType("text").IsRequired();
        builder.Property(u => u.PhoneNumber).HasColumnType("text");
        builder.Property(u => u.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(u => u.PhoneNumber).IsUnique().HasFilter("phone_number IS NOT NULL").HasDatabaseName("ux_users_phone_number");
        builder.HasOne<CountryRecord>().WithMany().HasForeignKey(u => u.CountryCode).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserRegistrationRecordConfiguration : IEntityTypeConfiguration<UserRegistrationRecord>
{
    public void Configure(EntityTypeBuilder<UserRegistrationRecord> builder)
    {
        builder.ToTable("user_registrations");
        builder.HasKey(r => r.UserId);
        builder.Property(r => r.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.TermsVersion).HasColumnType("text").HasMaxLength(32).IsRequired();
        builder.Property(r => r.TermsAcceptedAt).HasColumnType("timestamptz");
        builder.Property(r => r.ReferralCode).HasColumnType("text").HasMaxLength(32);

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<UserRegistrationRecord>(r => r.UserId);
    }
}

/// <summary>Seule une adresse vérifiée est unique : une adresse en attente ne bloque personne (UC-008 A4).</summary>
internal sealed class UserEmailRecordConfiguration : IEntityTypeConfiguration<UserEmailRecord>
{
    public const string VerifiedEmailIndex = "ux_user_emails_verified_email";

    public void Configure(EntityTypeBuilder<UserEmailRecord> builder)
    {
        builder.ToTable("user_emails");
        builder.HasKey(e => e.UserId);
        builder.Property(e => e.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(e => e.Email).HasColumnType("text").IsRequired();
        builder.Property(e => e.VerifiedAt).HasColumnType("timestamptz");

        builder.HasIndex(e => e.Email).IsUnique().HasFilter("verified_at IS NOT NULL").HasDatabaseName(VerifiedEmailIndex);
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<UserEmailRecord>(e => e.UserId);
    }
}

internal sealed class UserGoogleIdentityRecordConfiguration : IEntityTypeConfiguration<UserGoogleIdentityRecord>
{
    public void Configure(EntityTypeBuilder<UserGoogleIdentityRecord> builder)
    {
        builder.ToTable("user_google_identities");
        builder.HasKey(g => g.UserId);
        builder.Property(g => g.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(g => g.GoogleId).HasColumnType("text").IsRequired();
        builder.Property(g => g.LinkedAt).HasColumnType("timestamptz");

        builder.HasIndex(g => g.GoogleId).IsUnique().HasDatabaseName("ux_user_google_identities_google_id");
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<UserGoogleIdentityRecord>(g => g.UserId);
    }
}

internal sealed class UserEmailConfirmationRecordConfiguration : IEntityTypeConfiguration<UserEmailConfirmationRecord>
{
    public void Configure(EntityTypeBuilder<UserEmailConfirmationRecord> builder)
    {
        builder.ToTable("user_email_confirmations");
        builder.HasKey(c => c.UserId);
        builder.Property(c => c.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.TokenHash).HasColumnType("bytea").IsRequired();
        builder.Property(c => c.SentAt).HasColumnType("timestamptz");
        builder.Property(c => c.ExpiresAt).HasColumnType("timestamptz");

        builder.HasIndex(c => c.TokenHash).IsUnique().HasDatabaseName("ux_user_email_confirmations_token_hash");
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<UserEmailConfirmationRecord>(c => c.UserId);
    }
}