using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Queries.CheckSiteAddress;

public interface ISiteAddressReader
{
    /// <summary>Celles de la liste qu'un autre compte que <paramref name="userId"/> tient.</summary>
    Task<IReadOnlyList<string>> TakenByOthers(Guid userId, IReadOnlyList<string> addresses, CancellationToken cancellationToken);
}

internal static class SiteAddressReaderExtensions
{
    /// <summary>L'adresse si elle est libre pour ce compte, sinon la suivante libre ; vide si aucune.</summary>
    public static async Task<string> FirstFree(
        this ISiteAddressReader reader, Guid userId, string address, CancellationToken cancellationToken)
    {
        var candidates = SiteAddress.Candidates(address).ToList();
        if (candidates.Count == 0)
        {
            return "";
        }

        var taken = await reader.TakenByOthers(userId, candidates, cancellationToken);
        return candidates.FirstOrDefault(candidate => !taken.Contains(candidate)) ?? "";
    }
}