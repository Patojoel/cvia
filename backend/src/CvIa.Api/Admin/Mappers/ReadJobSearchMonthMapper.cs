using CvIa.Api.Admin.Requests;
using CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;

namespace CvIa.Api.Admin.Mappers;

internal static class ReadJobSearchMonthMapper
{
    public static GetJobSearchMonthQuery ToQuery(string month) =>
        PastOrCurrentMonthAttribute.TryParse(month, out var first)
            ? new GetJobSearchMonthQuery(first)
            : throw new InvalidOperationException("Le mois est validé sur le paramètre.");
}