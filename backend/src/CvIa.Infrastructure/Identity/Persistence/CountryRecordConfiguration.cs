using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class CountryRecordConfiguration : IEntityTypeConfiguration<CountryRecord>
{
    public void Configure(EntityTypeBuilder<CountryRecord> builder)
    {
        builder.ToTable("countries", table =>
        {
            table.HasCheckConstraint("ck_countries_otp_channels", "otp_channels <@ ARRAY['sms','whatsapp'] AND cardinality(otp_channels) >= 1");
            table.HasCheckConstraint("ck_countries_default_language", "default_language IN ('fr','en')");
        });
        builder.HasKey(c => c.Code);
        builder.Property(c => c.Code).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.DialCode).HasColumnType("text").IsRequired();
        builder.Property(c => c.NationalNumberLength).HasColumnType("smallint");
        builder.Property(c => c.OtpChannels).HasColumnType("text[]").IsRequired();
        builder.Property(c => c.DefaultLanguage).HasColumnType("text").IsRequired();
        builder.Property(c => c.IsActive).HasColumnType("boolean");
        builder.Property(c => c.Version).HasColumnType("integer").IsConcurrencyToken();

        // Données de référence (PRD §6) : seul le Cameroun est ouvert, avec WhatsApp seul (UC-111).
        builder.HasData(
            Country("CM", "237", 9, "fr", isActive: true, channel: "whatsapp"),
            Country("CI", "225", 10, "fr", isActive: false),
            Country("SN", "221", 9, "fr", isActive: false),
            Country("NG", "234", 10, "en", isActive: false),
            Country("GH", "233", 9, "en", isActive: false),
            Country("BJ", "229", 10, "fr", isActive: false, channel: "whatsapp"),
            Country("BF", "226", 8, "fr", isActive: false, channel: "whatsapp"));
    }

    private static CountryRecord Country(string code, string dialCode, short length, string language, bool isActive, string channel = "sms") =>
        new()
        {
            Code = code,
            DialCode = dialCode,
            NationalNumberLength = length,
            OtpChannels = [channel],
            DefaultLanguage = language,
            IsActive = isActive,
        };
}