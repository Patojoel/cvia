namespace CvIa.Application.Cv.Queries.GetMyCvChoices;

public interface ICvChoicesReader
{
    Task<CvChoicesReadModel> ForCountry(string countryCode, string language, CancellationToken cancellationToken);
}