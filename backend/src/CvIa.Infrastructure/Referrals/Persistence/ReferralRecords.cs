using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Referrals.Persistence;

/// <summary>UC-105 : le code d'un compte.</summary>
internal sealed class ReferralCodeRecord
{
    public Guid UserId { get; set; }
    public string Code { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>UC-105 : un filleul (<see cref="UserId"/>) et son parrain.</summary>
internal sealed class ReferralRecord
{
    public Guid UserId { get; set; }
    public Guid ReferrerId { get; set; }
    public DateTimeOffset ReferredAt { get; set; }
}

/// <summary>UC-106 : l'étape « récompensé », insérée une fois par filleul.</summary>
internal sealed class ReferralRewardRecord
{
    public Guid UserId { get; set; }
    public Guid ReferrerId { get; set; }
    public Guid PaymentId { get; set; }
    public int Credits { get; set; }
    public int ReferrerCredits { get; set; }
    public DateTimeOffset RewardedAt { get; set; }
}

internal sealed class ReferralCodeRecordConfiguration : IEntityTypeConfiguration<ReferralCodeRecord>
{
    public void Configure(EntityTypeBuilder<ReferralCodeRecord> builder)
    {
        builder.ToTable("referral_codes");
        builder.HasKey(c => c.UserId);
        builder.Property(c => c.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.Code).HasColumnType("text").HasMaxLength(ReferralRules.CodeLength).IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(c => c.Code).IsUnique().HasDatabaseName("ux_referral_codes_code");
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<ReferralCodeRecord>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReferralRecordConfiguration : IEntityTypeConfiguration<ReferralRecord>
{
    public void Configure(EntityTypeBuilder<ReferralRecord> builder)
    {
        builder.ToTable("referrals", table => table.HasCheckConstraint("ck_referrals_not_self", "user_id <> referrer_id"));
        // R2 : un filleul n'a qu'un parrain.
        builder.HasKey(r => r.UserId);
        builder.Property(r => r.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.ReferrerId).HasColumnType("uuid");
        builder.Property(r => r.ReferredAt).HasColumnType("timestamptz");

        builder.HasIndex(r => new { r.ReferrerId, r.ReferredAt }).IsDescending(false, true).HasDatabaseName("ix_referrals_referrer");
        builder.HasOne<UserRecord>().WithOne().HasForeignKey<ReferralRecord>(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(r => r.ReferrerId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReferralRewardRecordConfiguration : IEntityTypeConfiguration<ReferralRewardRecord>
{
    public void Configure(EntityTypeBuilder<ReferralRewardRecord> builder)
    {
        builder.ToTable("referral_rewards", table =>
            table.HasCheckConstraint("ck_referral_rewards_credits", "credits > 0 AND referrer_credits >= 0"));
        // R4 : une seule récompense par filleul.
        builder.HasKey(r => r.UserId);
        builder.Property(r => r.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.ReferrerId).HasColumnType("uuid");
        builder.Property(r => r.PaymentId).HasColumnType("uuid");
        builder.Property(r => r.Credits).HasColumnType("integer");
        builder.Property(r => r.ReferrerCredits).HasColumnType("integer");
        builder.Property(r => r.RewardedAt).HasColumnType("timestamptz");

        builder.HasIndex(r => new { r.ReferrerId, r.RewardedAt }).HasDatabaseName("ix_referral_rewards_referrer");
        builder.HasOne<ReferralRecord>().WithOne().HasForeignKey<ReferralRewardRecord>(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}