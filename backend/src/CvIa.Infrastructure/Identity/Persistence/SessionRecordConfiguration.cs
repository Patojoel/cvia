using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class SessionRecordConfiguration : IEntityTypeConfiguration<SessionRecord>
{
    public void Configure(EntityTypeBuilder<SessionRecord> builder)
    {
        builder.ToTable("sessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasAlternateKey(s => new { s.UserId, s.Id }).HasName("ux_sessions_user_id_id");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId);
    }
}

internal sealed class SessionStateRecordConfiguration : IEntityTypeConfiguration<SessionStateRecord>
{
    public void Configure(EntityTypeBuilder<SessionStateRecord> builder)
    {
        builder.ToTable("session_states", table =>
            table.HasCheckConstraint("ck_session_states_step", "step IN ('opened','renewed','logged_out','revoked')"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.SessionId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");

        builder.HasAlternateKey(s => new { s.UserId, s.Id }).HasName("ux_session_states_user_id_id");
        builder.HasIndex(s => new { s.UserId, s.SessionId }).HasDatabaseName("ix_session_states_user_session");
        builder.HasOne<SessionRecord>().WithMany().HasForeignKey(s => new { s.UserId, s.SessionId }).HasPrincipalKey(s => new { s.UserId, s.Id });
    }
}

internal sealed class SessionCompletedStepRecordConfiguration : IEntityTypeConfiguration<SessionCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<SessionCompletedStepRecord> builder)
    {
        builder.ToTable("session_completed_steps");
        builder.HasKey(s => s.StateId);
        builder.Property(s => s.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.SessionId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasOne<SessionStateRecord>().WithOne().HasForeignKey<SessionCompletedStepRecord>(s => new { s.UserId, s.StateId })
            .HasPrincipalKey<SessionStateRecord>(s => new { s.UserId, s.Id }).HasConstraintName("fk_session_completed_steps_states");
        builder.HasOne<SessionRecord>().WithMany().HasForeignKey(s => new { s.UserId, s.SessionId }).HasPrincipalKey(s => new { s.UserId, s.Id })
            .HasConstraintName("fk_session_completed_steps_sessions");
    }
}

internal sealed class SessionRefreshTokenRecordConfiguration : IEntityTypeConfiguration<SessionRefreshTokenRecord>
{
    public void Configure(EntityTypeBuilder<SessionRefreshTokenRecord> builder)
    {
        builder.ToTable("session_refresh_tokens");
        builder.HasKey(t => t.StateId);
        builder.Property(t => t.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(t => t.UserId).HasColumnType("uuid");
        builder.Property(t => t.SessionId).HasColumnType("uuid");
        builder.Property(t => t.TokenHash).HasColumnType("bytea").IsRequired();
        builder.Property(t => t.IssuedAt).HasColumnType("timestamptz");
        builder.Property(t => t.ExpiresAt).HasColumnType("timestamptz");

        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("ux_session_refresh_tokens_token_hash");
        builder.HasIndex(t => new { t.UserId, t.SessionId, t.IssuedAt }).IsDescending(false, false, true).HasDatabaseName("ix_session_refresh_tokens_session_issued");
        builder.HasOne<SessionRecord>().WithMany().HasForeignKey(t => new { t.UserId, t.SessionId }).HasPrincipalKey(s => new { s.UserId, s.Id });
    }
}