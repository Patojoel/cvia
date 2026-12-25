using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.ChangeCountryDefaultLanguage;

public sealed class ChangeCountryDefaultLanguageHandler(ICountryRepository countries, TimeProvider clock)
    : ICommandHandler<ChangeCountryDefaultLanguageCommand, ChangeCountryDefaultLanguageResponse>
{
    public async Task<ChangeCountryDefaultLanguageResponse> Handle(ChangeCountryDefaultLanguageCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Find(command.CountryCode, cancellationToken) ?? throw new CountryNotFound();
        var isChanged = country.ChangeDefaultLanguage(command.Language, command.Version, command.AdminId, clock.GetUtcNow());
        await countries.Save(country, cancellationToken);
        return new ChangeCountryDefaultLanguageResponse(isChanged);
    }
}