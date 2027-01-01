namespace CvIa.Domain.JobCatalog;

/// <summary>
/// Le contact gardé d'une annonce. N'importe qui peut recopier une annonce avec son propre contact sur un site ouvert à tous : une copie
/// n'en donne jamais, et quand deux pages en écrivent un, seul reste ce qu'elles écrivent toutes les deux.
/// </summary>
public sealed record PostingContact(string? Email, string? Phone)
{
    /// <summary>Gardé vide exprès : aucun des deux contacts n'est sûr.</summary>
    public static readonly PostingContact Contested = new(null, null);

    public static PostingContact? Of(CatalogPosting posting)
    {
        ArgumentNullException.ThrowIfNull(posting);
        return posting.Email is null && posting.Phone is null ? null : new PostingContact(posting.Email, posting.Phone);
    }

    /// <summary>Ce qui reste après la lecture d'une copie.</summary>
    public static PostingContact? AfterCopy(PostingContact? kept, PostingContact? copy) =>
        kept is null || copy is null ? kept : Shared(kept, copy);

    /// <summary>
    /// Ce qui reste quand la page d'origine est relue. <paramref name="isCopied"/> : une autre page porte l'annonce. Changer alors de
    /// contact serait détourner une annonce que d'autres confirment.
    /// </summary>
    public static PostingContact? AfterChange(PostingContact? kept, PostingContact? read, bool isCopied) =>
        kept == Contested ? kept
        : !isCopied || read is null ? read
        : Shared(kept ?? Contested, read);

    /// <summary>Le même contact écrit des deux côtés, ou aucun d'un côté ni de l'autre.</summary>
    public static bool IsSame(PostingContact? one, PostingContact? other) =>
        Same(one?.Email, other?.Email) && Same(one?.Phone, other?.Phone);

    private static PostingContact Shared(PostingContact kept, PostingContact other) => new(
        Same(kept.Email, other.Email) ? kept.Email : null, Same(kept.Phone, other.Phone) ? kept.Phone : null);

    private static bool Same(string? kept, string? other) => string.Equals(kept, other, StringComparison.OrdinalIgnoreCase);
}