using CvIa.Domain.Cv;
using CvIa.Infrastructure.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CvIa.Infrastructure.Cv.Persistence;

internal sealed class OccupationRecordConfiguration : IEntityTypeConfiguration<OccupationRecord>
{
    public void Configure(EntityTypeBuilder<OccupationRecord> builder)
    {
        builder.ToTable("occupations", table => table.HasCheckConstraint("ck_occupations_language", "language IN ('fr','en')"));
        // La clé sert aussi d'index à la lecture : les métiers d'un pays et d'une langue, triés par position.
        builder.HasKey(o => new { o.CountryCode, o.Language, o.Position });
        builder.Property(o => o.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(o => o.Language).HasColumnType("text").ValueGeneratedNever();
        builder.Property(o => o.Position).HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(o => o.Title).HasColumnType("text").IsRequired();
        builder.Property(o => o.FeminineTitle).HasColumnType("text");
        builder.Property(o => o.Tasks).HasColumnType("text[]").IsRequired();
        builder.Property(o => o.Skills).HasColumnType("text[]").IsRequired();
        builder.HasOne<CountryRecord>().WithMany().HasForeignKey(o => o.CountryCode).OnDelete(DeleteBehavior.Restrict);

        builder.HasData([.. Seed("fr", CameroonOccupations.French), .. Seed("en", CameroonOccupations.English)]);
    }

    private static IEnumerable<OccupationRecord> Seed(string language, CameroonOccupations.Occupation[] occupations) =>
        occupations.Select((occupation, index) => new OccupationRecord
        {
            CountryCode = "CM",
            Language = language,
            Position = (short)(index + 1),
            Title = occupation.Title,
            FeminineTitle = occupation.Feminine,
            Tasks = occupation.Tasks,
            Skills = occupation.Skills,
        });
}

internal sealed class CvChoiceListRecordConfiguration : IEntityTypeConfiguration<CvChoiceListRecord>
{
    public const string Cities = "cities";
    public const string Degrees = "degrees";
    public const string Languages = "languages";

    private static readonly string[] CameroonCities =
        ["Douala", "Yaoundé", "Bafoussam", "Garoua", "Bamenda", "Maroua", "Ngaoundéré", "Bertoua", "Kribi", "Limbe", "Buea", "Ebolowa"];

    public void Configure(EntityTypeBuilder<CvChoiceListRecord> builder)
    {
        builder.ToTable("cv_choice_lists", table =>
        {
            table.HasCheckConstraint("ck_cv_choice_lists_language", "language IN ('fr','en')");
            table.HasCheckConstraint("ck_cv_choice_lists_kind", "kind IN ('cities','degrees','languages')");
        });
        builder.HasKey(c => new { c.CountryCode, c.Language, c.Kind });
        builder.Property(c => c.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(c => c.Language).HasColumnType("text").ValueGeneratedNever();
        builder.Property(c => c.Kind).HasColumnType("text").ValueGeneratedNever();
        builder.Property(c => c.Choices).HasColumnType("text[]").IsRequired();
        builder.HasOne<CountryRecord>().WithMany().HasForeignKey(c => c.CountryCode).OnDelete(DeleteBehavior.Restrict);

        // Le Cameroun a deux systèmes scolaires : chaque langue propose d'abord les diplômes du sien.
        builder.HasData(
            Cameroon("fr", Cities, CameroonCities),
            Cameroon("en", Cities, CameroonCities),
            Cameroon("fr", Degrees, ["CEP", "BEPC", "CAP", "Probatoire", "Baccalauréat", "BTS", "HND", "Licence", "Master", "Doctorat", "Formation courte"]),
            Cameroon("en", Degrees, ["First School Leaving Certificate", "GCE O Level", "GCE A Level", "HND", "BTS", "Bachelor's degree", "Master's degree", "PhD", "Short course"]),
            Cameroon("fr", Languages, ["Français", "Anglais", "Pidgin", "Fulfulde", "Ewondo", "Duala"]),
            Cameroon("en", Languages, ["English", "French", "Pidgin", "Fulfulde", "Ewondo", "Duala"]));
    }

    private static CvChoiceListRecord Cameroon(string language, string kind, string[] choices) =>
        new() { CountryCode = "CM", Language = language, Kind = kind, Choices = choices };
}

internal sealed class OccupationSuggestionRecordConfiguration : IEntityTypeConfiguration<OccupationSuggestionRecord>
{
    public void Configure(EntityTypeBuilder<OccupationSuggestionRecord> builder)
    {
        builder.ToTable("occupation_suggestions", table =>
        {
            table.HasCheckConstraint("ck_occupation_suggestions_language", "language IN ('fr','en')");
            table.HasCheckConstraint("ck_occupation_suggestions_title", $"char_length(title_key) <= {JobChoicesRules.MaxTitle}");
            table.HasCheckConstraint(
                "ck_occupation_suggestions_sizes",
                $"cardinality(tasks) <= {JobChoicesRules.MaxTasks} AND cardinality(skills) <= {JobChoicesRules.MaxSkills} AND cardinality(degrees) <= {JobChoicesRules.MaxDegrees}");
        });
        builder.HasKey(s => new { s.CountryCode, s.Language, s.TitleKey });
        builder.Property(s => s.CountryCode).HasColumnType("char(2)").ValueGeneratedNever();
        builder.Property(s => s.Language).HasColumnType("text").ValueGeneratedNever();
        builder.Property(s => s.TitleKey).HasColumnType("text").ValueGeneratedNever();
        builder.Property(s => s.Tasks).HasColumnType("text[]").IsRequired();
        builder.Property(s => s.Skills).HasColumnType("text[]").IsRequired();
        builder.Property(s => s.Degrees).HasColumnType("text[]").IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnType("timestamptz");
        builder.HasOne<CountryRecord>().WithMany().HasForeignKey(s => s.CountryCode).OnDelete(DeleteBehavior.Restrict);
    }
}