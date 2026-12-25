using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.UnitTests.JobAlerts;

/// <summary>UC-103 : ce qu'une alerte demande et les annonces qui la concernent. Annonces fictives.</summary>
public sealed class JobAlertTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly JobAlertCriteria Accountant = new("Comptable", "Douala", "", OfferFitLevels.Close);

    [Fact]
    public void UC103_R2_an_account_has_three_alerts_at_most()
    {
        Assert.Equal(Accountant, Create(Accountant, existing: 2).Criteria);
        Assert.Throws<JobAlertLimit>(() => Create(Accountant, existing: 3));
    }

    [Theory]
    [InlineData("comptable 699 00 00 00", "Douala")]
    [InlineData("comptable", "awa@exemple.test")]
    public void UC103_R1_only_a_job_and_a_town_leave_for_the_provider(string job, string town) =>
        Assert.Throws<JobSearchInvalid>(() => Create(Accountant with { Job = job, Town = town }));

    [Theory]
    [InlineData("other", OfferFitLevels.Close)]
    [InlineData("cdi", OfferFitLevels.Far)]
    [InlineData("cdi", "")]
    public void UC103_R1_a_contract_or_a_closeness_out_of_the_list_is_refused(string contract, string level) =>
        Assert.Throws<JobAlertInvalid>(() => Create(Accountant with { ContractType = contract, MinLevel = level }));

    [Theory]
    [InlineData("https://www.minajobs.net/offre/1", true)]
    [InlineData("https://minajobs.net/offre/1", true)]
    [InlineData("http://www.minajobs.net/offre/1", false)]
    [InlineData("https://minajobs.net.piege.test/offre/1", false)]
    [InlineData("https://fauxminajobs.net/offre/1", false)]
    [InlineData("https://docs.google.com/document/d/abc", false)]
    [InlineData("https://espace.emploi.cm/brouillon", false)]
    [InlineData("https://emploi.cm/brouillon?token=XYZ", false)]
    [InlineData("https://www.linkedin.com/jobs/view/123", true)]
    [InlineData("https://cm.linkedin.com/jobs/view/comptable-123", true)]
    [InlineData("https://www.linkedin.com/comm/jobs/view/123?midToken=abc&otpToken=def", false)]
    [InlineData("https://www.linkedin.com/in/awa-ngono", false)]
    [InlineData("https://cm.indeed.com/viewjob?jk=0a1b2c", true)]
    [InlineData("https://cm.indeed.com/viewjob?jk=0a1b2c&tk=session", false)]
    [InlineData("https://t.indeed.com/r?target=https://piege.test/offre", false)]
    public void UC103_R3_only_a_page_of_a_known_job_site_is_shared_with_others(string url, bool isPublic) =>
        Assert.Equal(isPublic, JobAlertRules.IsPublicSite(url));

    [Theory]
    [InlineData("Aide-comptable H/F", "Douala, Akwa", true)]
    [InlineData("Comptables confirmés", "douala", true)]
    [InlineData("Comptable", "Yaoundé", false)]
    [InlineData("Chauffeur", "Douala", false)]
    public void UC103_an_offer_read_for_someone_else_counts_when_the_job_and_the_town_are_the_same(string title, string location, bool isAbout) =>
        Assert.Equal(isAbout, JobAlertRules.IsAbout(Accountant, Posting(title, location)));

    [Theory]
    [InlineData("cdi", "", true)]
    [InlineData("cdd", "", false)]
    [InlineData("", "Contrat à durée indéterminée à pourvoir.", true)]
    [InlineData("", "Stage de 6 mois.", false)]
    [InlineData("", "Stage de 6 mois, puis CDI.", true)]
    [InlineData("", "Poste à pourvoir vite.", true)]
    public void UC103_R1_an_offer_that_only_names_another_contract_is_left_out(string known, string text, bool fits) =>
        Assert.Equal(fits, JobAlertRules.FitsContract(
            Accountant with { ContractType = "cdi" }, new AlertPosting(Posting("Comptable", "Douala") with { Text = text }, known)));

    [Theory]
    [InlineData(OfferFitLevels.Close, OfferFitLevels.VeryClose, true)]
    [InlineData(OfferFitLevels.Close, OfferFitLevels.Close, true)]
    [InlineData(OfferFitLevels.VeryClose, OfferFitLevels.Close, false)]
    [InlineData(OfferFitLevels.Close, OfferFitLevels.Far, false)]
    public void UC103_R4_an_offer_is_shown_when_it_is_close_enough(string wanted, string level, bool isShown) =>
        Assert.Equal(isShown, JobAlertRules.IsShown(wanted, level));

    private static JobAlert Create(JobAlertCriteria criteria, int existing = 0) =>
        JobAlert.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), criteria, existing, Now);

    private static JobPosting Posting(string title, string location) =>
        new(title, "Groupe Exemple", location, "", "https://exemple.test/1", "exemple.test", PostedOn: null);
}