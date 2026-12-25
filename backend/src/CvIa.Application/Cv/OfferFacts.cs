using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv;

/// <summary>UC-062 et UC-098 : les faits du CV et ce qu'un texte adressé à l'employeur peut citer de son annonce.</summary>
public static class OfferFacts
{
    public static string OfCv(CvDocument cv) => string.Join('\n', new[] { TailoredCvRules.FactsOf(cv), cv.Identity.FullName, cv.Identity.City }
        .Concat(cv.Languages.Select(language => language.Name))
        .Concat(cv.Interests));

    public static OfferMention Mention(JobOfferSheet sheet) => new(sheet.Title, sheet.Company, sheet.Location, sheet.Skills);
}