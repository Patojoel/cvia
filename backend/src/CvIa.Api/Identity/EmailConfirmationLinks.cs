using CvIa.Api.Identity.Google;
using CvIa.Application.Identity.Ports;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity;

/// <summary>Le lien de l'e-mail part de l'adresse publique du front (section <c>Frontend</c>), jamais de l'hôte de la requête.</summary>
internal sealed class EmailConfirmationLinks(IOptions<FrontendOptions> frontend) : IEmailConfirmationLinks
{
    public string For(string token) => frontend.Value.EmailConfirmationUrl(token);
}