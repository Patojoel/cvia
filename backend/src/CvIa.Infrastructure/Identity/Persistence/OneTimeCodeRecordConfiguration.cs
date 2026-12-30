using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class OneTimeCodeRecordConfiguration : IEntityTypeConfiguration<OneTimeCodeRecord>
{
    public void Configure(EntityTypeBuilder<OneTimeCodeRecord> builder)
    {
        builder.ToTable("one_time_codes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.PhoneFingerprint).HasColumnType("bytea").IsRequired();
        builder.Property(c => c.DeviceId).HasColumnType("uuid");
        builder.Property(c => c.CodeHash).HasColumnType("bytea").IsRequired();
        builder.Property(c => c.SentAt).HasColumnType("timestamptz");
        builder.Property(c => c.ExpiresAt).HasColumnType("timestamptz");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(c => new { c.PhoneFingerprint, c.SentAt }).IsDescending(false, true).HasDatabaseName("ix_one_time_codes_phone_sent");
        builder.HasIndex(c => new { c.DeviceId, c.SentAt }).HasDatabaseName("ix_one_time_codes_device_sent");
        // UC-111 R4 : le budget d'envoi compte les codes des dernières 24 heures, tous numéros confondus.
        builder.HasIndex(c => c.SentAt).HasDatabaseName("ix_one_time_codes_sent");

        builder.HasOne(c => c.Context).WithOne().HasForeignKey<OneTimeCodeContextRecord>(c => c.OneTimeCodeId);
    }
}

internal sealed class OneTimeCodeContextRecordConfiguration : IEntityTypeConfiguration<OneTimeCodeContextRecord>
{
    public void Configure(EntityTypeBuilder<OneTimeCodeContextRecord> builder)
    {
        builder.ToTable("one_time_code_contexts", table =>
        {
            table.HasCheckConstraint("ck_one_time_code_contexts_channel", "channel IN ('sms','whatsapp')");
            table.HasCheckConstraint("ck_one_time_code_contexts_ui_language", "ui_language IN ('fr','en')");
            table.HasCheckConstraint("ck_one_time_code_contexts_purpose", "purpose IN ('sign_in','add_phone_number','delete_account')");
        });
        builder.HasKey(c => c.OneTimeCodeId);
        builder.Property(c => c.OneTimeCodeId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").IsRequired();
        builder.Property(c => c.Channel).HasColumnType("text").IsRequired();
        builder.Property(c => c.UiLanguage).HasColumnType("text").IsRequired();
        builder.Property(c => c.TermsVersion).HasColumnType("text").HasMaxLength(32).IsRequired();
        builder.Property(c => c.RequestedByUserId).HasColumnType("uuid");
        builder.Property(c => c.Purpose).HasColumnType("text").IsRequired();

        builder.HasOne<CountryRecord>().WithMany().HasForeignKey(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);
        // UC-011 : à l'effacement du compte, le code reste (il compte dans les limites du numéro) mais n'est plus lié à personne ;
        // un code de suppression ou d'ajout sans compte ne sert plus à rien (son but ne correspond à aucune demande).
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(c => c.RequestedByUserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(c => c.RequestedByUserId).HasDatabaseName("ix_one_time_code_contexts_requested_by");
    }
}

internal sealed class OneTimeCodeStateRecordConfiguration : IEntityTypeConfiguration<OneTimeCodeStateRecord>
{
    public void Configure(EntityTypeBuilder<OneTimeCodeStateRecord> builder)
    {
        builder.ToTable("one_time_code_states");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.OneTimeCodeId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.RequestedAt).HasColumnType("timestamptz");
        builder.Property(s => s.DeviceId).HasColumnType("uuid");

        builder.HasIndex(s => s.OneTimeCodeId).HasDatabaseName("ix_one_time_code_states_code");
        builder.HasOne<OneTimeCodeRecord>().WithMany().HasForeignKey(s => s.OneTimeCodeId);
    }
}

internal sealed class OneTimeCodeCompletedStepRecordConfiguration : IEntityTypeConfiguration<OneTimeCodeCompletedStepRecord>
{
    public void Configure(EntityTypeBuilder<OneTimeCodeCompletedStepRecord> builder)
    {
        builder.ToTable("one_time_code_completed_steps", table =>
            table.HasCheckConstraint("ck_one_time_code_completed_steps_outcome", "outcome IN ('confirmed','rejected')"));
        builder.HasKey(s => s.StateId);
        builder.Property(s => s.StateId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.OneTimeCodeId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").IsRequired();
        builder.Property(s => s.Outcome).HasColumnType("text").IsRequired();
        builder.Property(s => s.CompletedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => s.OneTimeCodeId).HasDatabaseName("ix_one_time_code_completed_steps_code");
        builder.HasOne<OneTimeCodeStateRecord>().WithOne().HasForeignKey<OneTimeCodeCompletedStepRecord>(s => s.StateId)
            .HasConstraintName("fk_one_time_code_completed_steps_states");
        builder.HasOne<OneTimeCodeRecord>().WithMany().HasForeignKey(s => s.OneTimeCodeId).HasConstraintName("fk_one_time_code_completed_steps_codes");
    }
}