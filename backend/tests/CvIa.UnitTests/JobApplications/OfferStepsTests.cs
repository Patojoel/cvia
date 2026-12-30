using CvIa.Domain.JobApplications;

namespace CvIa.UnitTests.JobApplications;

public sealed class OfferStepsTests
{
    [Theory]
    [InlineData(null, false, OfferSteps.New)]
    [InlineData(null, true, OfferSteps.ToSend)]
    [InlineData(ApplicationStages.Sent, true, OfferSteps.Sent)]
    [InlineData(ApplicationStages.Sent, false, OfferSteps.Sent)]
    [InlineData(ApplicationStages.Interview, true, OfferSteps.Answered)]
    [InlineData(ApplicationStages.Refused, false, OfferSteps.Answered)]
    [InlineData(ApplicationStages.Accepted, true, OfferSteps.Answered)]
    public void UC113_R2_the_step_of_an_offer_comes_from_its_cv_and_its_application(string? stage, bool hasTailoredCv, string step) =>
        Assert.Equal(step, OfferSteps.Of(stage, hasTailoredCv));

    [Fact]
    public void UC113_R3_the_most_advanced_step_wins() =>
        Assert.Equal(
            [OfferSteps.New, OfferSteps.ToSend, OfferSteps.Sent, OfferSteps.Answered],
            new[] { OfferSteps.Answered, OfferSteps.New, OfferSteps.Sent, OfferSteps.ToSend }.OrderBy(OfferSteps.RankOf));
}