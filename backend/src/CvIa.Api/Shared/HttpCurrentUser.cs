using CvIa.Application.Shared;

namespace CvIa.Api.Shared;

/// <summary>L'utilisateur de la requête, lu dans le claim <c>sub</c> du JWT.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            // Derrière la politique d'authentification, un jeton sans sub valide n'arrive jamais ici.
            var sub = accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return Guid.TryParse(sub, out var id)
                ? id
                : throw new InvalidOperationException("Le claim 'sub' est absent ou n'est pas un Guid.");
        }
    }
}