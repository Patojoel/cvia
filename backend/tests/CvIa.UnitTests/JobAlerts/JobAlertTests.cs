using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.JobCatalog;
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
    [InlineData("cdi", "", "cdi")]
    [InlineData("cdd", "Évolution en CDI possible.", "cdd")]
    [InlineData("", "Contrat à durée indéterminée à pourvoir.", "cdi")]
    [InlineData("other", "Stage de 6 mois.", "internship")]
    [InlineData("", "Stage de 6 mois, puis CDI.", "cdi,internship")]
    [InlineData("", "Poste à pourvoir vite.", "")]
    public void UC103_R1_a_posting_names_the_contract_of_its_sheet_or_those_of_its_text(string known, string text, string named) =>
        Assert.Equal(named, string.Join(',', PostingContracts.Named(known, text)));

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