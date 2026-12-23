using CvIa.Domain.Ai;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.UnitTests.JobOffers;

/// <summary>UC-050 à UC-053 : texte, image, limite du jour, bornes de la fiche, correction.</summary>
public sealed class JobOfferTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private static readonly JobOfferSheet Sheet = new(
        " Comptable ", "Sotrac", "Douala", "CDI", ["Tenir la comptabilité", " "], ["Sage", "sage", "Excel"], "Licence", "2 ans", "FR", null);

    [Fact]
    public void UC050_R2_a_text_must_hold_between_100_and_15000_characters()
    {
        Assert.Throws<JobOfferTextTooShort>(() => JobOfferRules.CheckText(new string('a', 99)));
        Assert.Throws<JobOfferTextTooLong>(() => JobOfferRules.CheckText(new string('a', 15_001)));
        Assert.Equal(new string('a', 100), JobOfferRules.CheckText($"  {new string('a', 100)}  "));
    }

    [Fact]
    public void UC051_R3_the_image_type_is_read_from_its_content()
    {
        Assert.Equal("image/png", JobOfferRules.ImageType([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00]));
        Assert.Equal("image/jpeg", JobOfferRules.ImageType([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Throws<JobOfferImageNotSupported>(() => JobOfferRules.ImageType("%PDF-1.7"u8));
        Assert.Throws<JobOfferImageNotSupported>(() => JobOfferRules.ImageType([]));
    }

    [Fact]
    public void UC050_R6_the_21st_offer_of_the_last_24_hours_is_refused()
    {
        JobOfferRules.CheckDailyLimit(19);
        Assert.Throws<JobOfferDailyLimit>(() => JobOfferRules.CheckDailyLimit(20));
    }

    [Fact]
    public void UC053_R1_the_sheet_is_cleaned_and_its_duplicates_removed()
    {
        var clean = JobOfferSheetRules.Validate(Sheet);

        Assert.Equal("Comptable", clean.Title);
        Assert.Equal("cdi", clean.ContractType);
        Assert.Equal(["Tenir la comptabilité"], clean.Missions);
        Assert.Equal(["Sage", "Excel"], clean.Skills);
        Assert.Equal("fr", clean.Language);
    }

    [Fact]
    public void UC053_a_sheet_out_of_bounds_is_refused()
    {
        Assert.Throws<JobOfferSheetInvalid>(() => JobOfferSheetRules.Validate(Sheet with { ContractType = "permanent" }));
        Assert.Throws<JobOfferSheetInvalid>(() => JobOfferSheetRules.Validate(Sheet with { Language = "de" }));
        Assert.Throws<JobOfferSheetInvalid>(() => JobOfferSheetRules.Validate(Sheet with { Title = new string('a', 121) }));
        Assert.Throws<JobOfferSheetInvalid>(() => JobOfferSheetRules.Validate(Sheet with { Skills = Enumerable.Range(0, 31).Select(i => $"s{i}").ToList() }));
    }

    [Fact]
    public void UC053_R2_an_offer_still_being_read_cannot_be_corrected()
    {
        var offer = JobOffer.Submit(Guid.CreateVersion7(), Guid.CreateVersion7(), JobOfferSource.Text, Guid.CreateVersion7(), Now);
        Assert.Throws<JobOfferNotReady>(() => offer.Correct(Sheet));

        offer.Fill(Sheet);
        offer.Correct(Sheet with { Company = "Orange" });
        Assert.Equal("Orange", offer.Sheet!.Company);
    }

    [Fact]
    public void UC060_R9_the_default_title_is_job_then_company()
    {
        Assert.Equal("Comptable · Sotrac", JobOfferSheetRules.TitleOf(JobOfferSheetRules.Validate(Sheet)));
        Assert.Equal("Comptable", JobOfferSheetRules.TitleOf(Sheet with { Title = "Comptable", Company = "" }));
    }

    [Fact]
    public void A_free_job_reserves_no_credits()
    {
        var job = AiJob.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), AiJobKinds.OfferRead, reservationId: null, "offer:1", Now);

        Assert.Null(job.ReservationId);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AiJob.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), AiJobKinds.OfferRead, Guid.Empty, "offer:2", Now));
    }

    [Fact]
    public void UC054_R1_skills_are_found_whatever_the_case_accents_and_plurals()
    {
        var sheet = Sheet with { Title = "Comptable", Skills = ["Sage", "Fiscalité", "Déclarations TVA", "SAP"] };

        var match = JobOfferMatch.Compute(sheet, "Aide-comptable chez Sotraco. Saisie sur SAGE, declaration tva, fiscalite des entreprises.");

        Assert.Equal(["Sage", "Fiscalité", "Déclarations TVA"], match.Present);
        Assert.Equal(["SAP"], match.Missing);
        Assert.Equal(80, match.Score); // 3/4 des compétences (60) + l'intitulé retrouvé (20)
    }

    [Fact]
    public void UC054_an_offer_without_listed_skills_is_scored_on_its_title_only()
    {
        Assert.Equal(100, JobOfferMatch.Compute(Sheet with { Title = "Comptable", Skills = [] }, "Comptable").Score);
        Assert.Equal(0, JobOfferMatch.Compute(Sheet with { Title = "Chauffeur", Skills = [] }, "Comptable").Score);
    }

    [Theory]
    [InlineData("https://Emploi.CM:443/offres/42/?utm_source=wa&ref=1&fbclid=x#apply", "https://emploi.cm/offres/42?ref=1")]
    [InlineData("  http://emploi.cm/offre  ", "http://emploi.cm/offre")]
    [InlineData("https://emploi.cm", "https://emploi.cm/")]
    public void UC052_a_link_is_normalized_so_the_same_offer_is_read_once(string raw, string expected) =>
        Assert.Equal(expected, JobOfferLinks.Normalize(raw));

    [Theory]
    [InlineData("ftp://emploi.cm/offre")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:pass@emploi.cm/")]
    [InlineData("/offres/42")]
    public void UC052_refuses_a_link_that_is_not_a_web_page(string raw) =>
        Assert.Throws<JobOfferLinkInvalid>(() => JobOfferLinks.Normalize(raw));

    [Fact]
    public void UC052_a_link_reading_is_reused_for_30_days()
    {
        var reading = new JobOfferLinkReading(Guid.CreateVersion7(), "h", "https://emploi.cm", Sheet, Now);

        Assert.True(reading.IsFresh(Now.AddDays(30)));
        Assert.False(reading.IsFresh(Now.AddDays(31)));
    }
}