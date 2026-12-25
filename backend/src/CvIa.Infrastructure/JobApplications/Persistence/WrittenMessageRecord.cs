using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.JobApplications.Persistence;

/// <summary>UC-098 : un message écrit par une tâche ; <see cref="Body"/> vide tant qu'elle n'a pas abouti.</summary>
internal sealed class WrittenMessageRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid OfferId { get; set; }
    public string Channel { get; set; } = "";
    public Guid JobId { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
}

internal sealed class WrittenMessageRecordConfiguration : IEntityTypeConfiguration<WrittenMessageRecord>
{
    public void Configure(EntityTypeBuilder<WrittenMessageRecord> builder)
    {
        builder.ToTable("written_messages", table => table.HasCheckConstraint("ck_written_messages_channel", "channel IN ('email','whatsapp')"));
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(m => m.UserId).HasColumnType("uuid");
        builder.Property(m => m.OfferId).HasColumnType("uuid");
        builder.Property(m => m.Channel).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(m => m.JobId).HasColumnType("uuid");
        builder.Property(m => m.Subject).HasColumnType("text").HasMaxLength(150);
        builder.Property(m => m.Body).HasColumnType("text").HasMaxLength(4000);

        builder.HasIndex(m => new { m.UserId, m.OfferId }).HasDatabaseName("ix_written_messages_user_offer");
        builder.HasIndex(m => m.OfferId).HasDatabaseName("ix_written_messages_offer");
        builder.HasIndex(m => m.JobId).IsUnique().HasDatabaseName("ux_written_messages_job");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<JobOfferRecord>().WithMany().HasForeignKey(m => m.OfferId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AiJobRecord>().WithMany().HasForeignKey(m => m.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}