using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobApplications.Persistence;

internal sealed class JobApplicationRecordConfiguration : IEntityTypeConfiguration<JobApplicationRecord>
{
    public const string OnePerOfferIndex = "ux_job_applications_user_offer";

    public void Configure(EntityTypeBuilder<JobApplicationRecord> builder)
    {
        builder.ToTable("job_applications");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(a => a.UserId).HasColumnType("uuid");
        builder.Property(a => a.OfferId).HasColumnType("uuid");
        builder.Property(a => a.TailoredCvId).HasColumnType("uuid");
        builder.Property(a => a.Note).HasColumnType("text").HasMaxLength(ApplicationRules.MaxNote).IsRequired();
        builder.Property(a => a.CreatedAt).HasColumnType("timestamptz");
        builder.Property(a => a.Version).HasColumnType("integer").IsConcurrencyToken();

        // UC-090 R2 : une candidature par offre ; l'index sert aussi à la liste du compte.
        builder.HasIndex(a => new { a.UserId, a.OfferId }).IsUnique().HasDatabaseName(OnePerOfferIndex);
        builder.HasIndex(a => a.OfferId).HasDatabaseName("ix_job_applications_offer");
        builder.HasIndex(a => a.TailoredCvId).HasDatabaseName("ix_job_applications_tailored_cv");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobOfferRecord>().WithMany().HasForeignKey(a => a.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<TailoredCvRecord>().WithMany().HasForeignKey(a => a.TailoredCvId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class JobApplicationSendRecordConfiguration : IEntityTypeConfiguration<JobApplicationSendRecord>
{
    public void Configure(EntityTypeBuilder<JobApplicationSendRecord> builder)
    {
        builder.ToTable("job_application_sends", table => table.HasCheckConstraint(
            "ck_job_application_sends_channel", "channel IN ('email','whatsapp','site')"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.ApplicationId).HasColumnType("uuid");
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Channel).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(s => s.Recipient).HasColumnType("text").HasMaxLength(2048).IsRequired();
        builder.Property(s => s.SentAt).HasColumnType("timestamptz");

        builder.HasIndex(s => new { s.ApplicationId, s.SentAt }).HasDatabaseName("ix_job_application_sends_application_sent");
        builder.HasIndex(s => new { s.UserId, s.SentAt }).HasDatabaseName("ix_job_application_sends_user_sent");
        builder.HasOne<JobApplicationRecord>().WithMany().HasForeignKey(s => s.ApplicationId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobApplicationMessageRecordConfiguration : IEntityTypeConfiguration<JobApplicationMessageRecord>
{
    public void Configure(EntityTypeBuilder<JobApplicationMessageRecord> builder)
    {
        builder.ToTable("job_application_messages");
        builder.HasKey(m => m.SendId);
        builder.Property(m => m.SendId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(m => m.UserId).HasColumnType("uuid");
        builder.Property(m => m.Subject).HasColumnType("text").HasMaxLength(ApplicationRules.MaxSubject).IsRequired();
        builder.Property(m => m.Body).HasColumnType("text").HasMaxLength(ApplicationRules.MaxBody).IsRequired();

        builder.HasIndex(m => m.UserId).HasDatabaseName("ix_job_application_messages_user");
        builder.HasOne<JobApplicationSendRecord>().WithOne().HasForeignKey<JobApplicationMessageRecord>(m => m.SendId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class JobApplicationStepRecordConfiguration : IEntityTypeConfiguration<JobApplicationStepRecord>
{
    public void Configure(EntityTypeBuilder<JobApplicationStepRecord> builder)
    {
        builder.ToTable("job_application_steps", table => table.HasCheckConstraint(
            "ck_job_application_steps_step", "step IN ('waiting','interview','refused','accepted')"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.ApplicationId).HasColumnType("uuid");
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.Step).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(s => s.OccursAt).HasColumnType("timestamptz");
        builder.Property(s => s.RecordedAt).HasColumnType("timestamptz");

        builder.HasIndex(s => new { s.ApplicationId, s.RecordedAt }).HasDatabaseName("ix_job_application_steps_application_recorded");
        builder.HasIndex(s => s.UserId).HasDatabaseName("ix_job_application_steps_user");
        builder.HasOne<JobApplicationRecord>().WithMany().HasForeignKey(s => s.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}