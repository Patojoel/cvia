using CvIa.Domain.Documents;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Documents.Persistence;

internal static class DocumentChecks
{
    public static string In(string column, IEnumerable<string> values) => $"{column} IN ({string.Join(", ", values.Select(v => $"'{v}'"))})";
}

internal sealed class CvLayoutRecordConfiguration : IEntityTypeConfiguration<CvLayoutRecord>
{
    public void Configure(EntityTypeBuilder<CvLayoutRecord> builder)
    {
        builder.ToTable("cv_layouts", table =>
        {
            table.HasCheckConstraint("ck_cv_layouts_template", DocumentChecks.In("template", CvTemplates.All));
            table.HasCheckConstraint("ck_cv_layouts_format", DocumentChecks.In("format", CvFormats.All));
        });
        builder.HasKey(l => l.UserId);
        builder.Property(l => l.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(l => l.Template).HasColumnType("text").IsRequired();
        builder.Property(l => l.Format).HasColumnType("text").IsRequired();
        builder.Property(l => l.ShowPhoto).HasColumnType("boolean");
        builder.Property(l => l.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(l => l.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CvLayoutRecord>(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CvStyleRecordConfiguration : IEntityTypeConfiguration<CvStyleRecord>
{
    public void Configure(EntityTypeBuilder<CvStyleRecord> builder)
    {
        builder.ToTable("cv_styles", table =>
        {
            table.HasCheckConstraint("ck_cv_styles_font", DocumentChecks.In("font", CvFonts.All));
            table.HasCheckConstraint("ck_cv_styles_text_size", DocumentChecks.In("text_size", CvTextSizes.All));
            table.HasCheckConstraint("ck_cv_styles_spacing", DocumentChecks.In("spacing", CvSpacings.All));
            table.HasCheckConstraint("ck_cv_styles_photo_shape", DocumentChecks.In("photo_shape", CvPhotoShapes.All));
        });
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(s => s.Font).HasColumnType("text").IsRequired();
        builder.Property(s => s.TextSize).HasColumnType("text").IsRequired();
        builder.Property(s => s.Spacing).HasColumnType("text").IsRequired();
        builder.Property(s => s.PhotoShape).HasColumnType("text").IsRequired();
        builder.Property(s => s.UpdatedAt).HasColumnType("timestamptz");
        builder.Property(s => s.Version).HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne<UserRecord>().WithOne().HasForeignKey<CvStyleRecord>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CvStyleColorsRecordConfiguration : IEntityTypeConfiguration<CvStyleColorsRecord>
{
    private const string Hex = "~ '^#[0-9A-F]{6}$'";

    public void Configure(EntityTypeBuilder<CvStyleColorsRecord> builder)
    {
        builder.ToTable("cv_style_colors", table =>
        {
            table.HasCheckConstraint("ck_cv_style_colors_accent", $"accent {Hex}");
            table.HasCheckConstraint("ck_cv_style_colors_text_color", $"text_color {Hex}");
            table.HasCheckConstraint("ck_cv_style_colors_background", $"background {Hex}");
        });
        builder.HasKey(c => c.UserId);
        builder.Property(c => c.UserId).HasColumnType("uuid").ValueGeneratedNever();
        builder.Property(c => c.Accent).HasColumnType("char(7)");
        builder.Property(c => c.TextColor).HasColumnType("char(7)");
        builder.Property(c => c.Background).HasColumnType("char(7)");

        builder.HasOne<CvStyleRecord>().WithOne().HasForeignKey<CvStyleColorsRecord>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DocumentCountryRecordConfiguration : IEntityTypeConfiguration<DocumentCountryRecord>
{
    public void Configure(EntityTypeBuilder<DocumentCountryRecord> builder)
    {
        builder.ToTable("document_countries", table =>
            table.HasCheckConstraint("ck_document_countries_default_format", DocumentChecks.In("default_format", CvFormats.All)));
        builder.HasKey(c => c.CountryCode);
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.DefaultFormat).HasColumnType("text").IsRequired();
        builder.HasOne<CountryRecord>().WithOne().HasForeignKey<DocumentCountryRecord>(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // UC-045 R2 (décision du user 2026-12-22) : le format proposé d'après le pays du compte.
        builder.HasData(
            new DocumentCountryRecord { CountryCode = "CM", DefaultFormat = CvFormats.AfricaFr },
            new DocumentCountryRecord { CountryCode = "CI", DefaultFormat = CvFormats.AfricaFr },
            new DocumentCountryRecord { CountryCode = "SN", DefaultFormat = CvFormats.AfricaFr },
            new DocumentCountryRecord { CountryCode = "NG", DefaultFormat = CvFormats.AfricaEn },
            new DocumentCountryRecord { CountryCode = "GH", DefaultFormat = CvFormats.AfricaEn },
            new DocumentCountryRecord { CountryCode = "BJ", DefaultFormat = CvFormats.AfricaFr },
            new DocumentCountryRecord { CountryCode = "BF", DefaultFormat = CvFormats.AfricaFr });
    }
}

internal sealed class DocumentCountryTemplateRecordConfiguration : IEntityTypeConfiguration<DocumentCountryTemplateRecord>
{
    private static readonly string[] Countries = ["CM", "CI", "SN", "NG", "GH", "BJ", "BF"];

    public void Configure(EntityTypeBuilder<DocumentCountryTemplateRecord> builder)
    {
        builder.ToTable("document_country_templates", table =>
            table.HasCheckConstraint("ck_document_country_templates_template", DocumentChecks.In("template", CvTemplates.All)));
        builder.HasKey(t => new { t.CountryCode, t.Template });
        builder.Property(t => t.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(t => t.Template).HasColumnType("text").ValueGeneratedNever();
        builder.Property(t => t.Position).HasColumnType("smallint");
        builder.HasIndex(t => new { t.CountryCode, t.Position }).IsUnique().HasDatabaseName("ux_document_country_templates_position");
        builder.HasOne<DocumentCountryRecord>().WithMany().HasForeignKey(t => t.CountryCode).OnDelete(DeleteBehavior.Cascade);

        // UC-041 R3 (décision du user 2026-12-22) : les 4 modèles dans tous les pays au lancement.
        builder.HasData(Countries.SelectMany(country => CvTemplates.All.Select((template, index) =>
            new DocumentCountryTemplateRecord { CountryCode = country, Template = template, Position = (short)(index + 1) })));
    }
}