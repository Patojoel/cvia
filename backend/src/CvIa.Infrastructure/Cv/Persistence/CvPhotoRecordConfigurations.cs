using CvIa.Domain.Cv;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class CvPhotoRecordConfiguration : IEntityTypeConfiguration<CvPhotoRecord>
{
    public void Configure(EntityTypeBuilder<CvPhotoRecord> builder)
    {
        builder.ToTable("cv_photos", table =>
        {
            table.HasCheckConstraint("ck_cv_photos_content_type", $"content_type IN ('{CvFiles.Jpeg}', '{CvFiles.Png}', '{CvFiles.Webp}')");
            table.HasCheckConstraint("ck_cv_photos_size", $"octet_length(content) <= {CvFiles.MaxPhotoBytes}");
        });
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(p => p.Content).HasColumnType("bytea").IsRequired();
        builder.Property(p => p.ContentType).HasColumnType("text").IsRequired();
        builder.Property(p => p.UploadedAt).HasColumnType("timestamptz");
        builder.Property(p => p.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CvPhotoRecord>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CvPhotoRetouchRecordConfiguration : IEntityTypeConfiguration<CvPhotoRetouchRecord>
{
    public void Configure(EntityTypeBuilder<CvPhotoRetouchRecord> builder)
    {
        builder.ToTable("cv_photo_retouches", table =>
        {
            table.HasCheckConstraint("ck_cv_photo_retouches_content_type", $"content_type IN ('{CvFiles.Jpeg}', '{CvFiles.Png}', '{CvFiles.Webp}')");
            table.HasCheckConstraint("ck_cv_photo_retouches_size", $"octet_length(content) <= {CvFiles.MaxPhotoBytes}");
        });
        builder.HasKey(r => r.UserId);
        builder.Property(r => r.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(r => r.Content).HasColumnType("bytea").IsRequired();
        builder.Property(r => r.ContentType).HasColumnType("text").IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnType("timestamptz");
        builder.Property(r => r.InUse).HasColumnType("boolean");

        // La retouche suit sa photo : retirée avec elle, et avec le compte.
        builder.HasOne<CvPhotoRecord>().WithOne().HasForeignKey<CvPhotoRetouchRecord>(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}