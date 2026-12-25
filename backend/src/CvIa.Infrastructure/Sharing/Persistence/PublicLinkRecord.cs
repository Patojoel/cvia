using CvIa.Domain.Sharing;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Documents.Persistence;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Sharing.Persistence;

/// <summary>UC-100 : un lien ouvert. Fermer le lien supprime la ligne.</summary>
internal sealed class PublicLinkRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Token { get; set; } = "";
    public string Kind { get; set; } = "";
    public Guid? TailoredCvId { get; set; }
    public bool ShowsPhone { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class PublicLinkRecordConfiguration : IEntityTypeConfiguration<PublicLinkRecord>
{
    public void Configure(EntityTypeBuilder<PublicLinkRecord> builder)
    {
        builder.ToTable("public_links", table =>
        {
            table.HasCheckConstraint("ck_public_links_kind", DocumentChecks.In("kind", PublicPageKinds.All));
            table.HasCheckConstraint("ck_public_links_page", "kind = 'cv' OR tailored_cv_id IS NULL");
        });
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(l => l.UserId).HasColumnType("uuid");
        builder.Property(l => l.Token).HasColumnType("text").HasMaxLength(22).IsRequired();
        builder.Property(l => l.Kind).HasColumnType("text").HasMaxLength(10).IsRequired();
        builder.Property(l => l.TailoredCvId).HasColumnType("uuid");
        builder.Property(l => l.ShowsPhone).HasColumnType("boolean");
        builder.Property(l => l.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(l => l.Token).IsUnique().HasDatabaseName("ux_public_links_token");
        builder.HasIndex(l => new { l.UserId, l.Kind, l.TailoredCvId }).IsUnique().AreNullsDistinct(false).HasDatabaseName("ux_public_links_page");
        builder.HasIndex(l => l.TailoredCvId).HasDatabaseName("ix_public_links_tailored_cv");
        builder.HasOne<UserRecord>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<TailoredCvRecord>().WithMany().HasForeignKey(l => l.TailoredCvId).OnDelete(DeleteBehavior.Cascade);
    }
}