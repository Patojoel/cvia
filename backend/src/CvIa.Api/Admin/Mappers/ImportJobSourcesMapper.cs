using CvIa.Application.JobCatalog.Commands.ImportJobSources;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin.Mappers;

internal static class ImportJobSourcesMapper
{
    public static ImportJobSourcesCommand ToCommand(string countryCode, byte[] content, IFormCollection form, ICurrentUser user) =>
        new(user.UserId, countryCode, content, form["isCountryConfirmed"] == "true");
}