using System.Security.Cryptography;
using System.Text;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-121 R12 : la même offre, quand l'un des deux sites n'écrit pas la ville. <see cref="Held"/> : ce qu'un compte garde d'une offre
/// obtenue. <see cref="Blocking"/> : ce qui, déjà gardé, dit qu'il l'a. Deux villes écrites font toujours deux offres.
/// </summary>
public sealed record PostingCopyMarks(string Held, IReadOnlyList<string> Blocking)
{
    public const string Prefix = "copy:";

    // 24 chiffres hexadécimaux suffisent, et la marque reste courte dans les mots de l'annonce.
    private const int Length = 24;

    /// <returns><c>null</c> sans employeur : le poste seul ne dit pas que c'est la même offre.</returns>
    public static PostingCopyMarks? Of(string countryCode, string title, string company, string location)
    {
        if (PostingFingerprint.Job(title, company) is not { } job)
        {
            return null;
        }

        var same = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{countryCode}|{job}")))[..Length];
        var (withTown, withoutTown) = ($"{Prefix}town:{same}", $"{Prefix}none:{same}");
        return PostingFingerprint.SaysTown(location)
            ? new PostingCopyMarks(withTown, [withoutTown])
            : new PostingCopyMarks(withoutTown, [withoutTown, withTown]);
    }
}