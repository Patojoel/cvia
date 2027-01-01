namespace CvIa.Domain.JobCatalog;

/// <summary>
/// Ce qui reconnaît une même annonce écrite en deux langues (UC-120 R9). Le contact doit être le même, ou manquer aux deux : sinon
/// n'importe qui ferait disparaître une vraie annonce derrière sa « traduction ».
/// </summary>
public sealed record PostingFace(
    string Company, string? Town, IReadOnlyList<string> Trades, DateOnly? PostedOn, DateOnly? Deadline, string Language,
    PostingContact? Contact)
{
    public bool IsTranslationOf(PostingFace other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var employer = PostingFingerprint.Employer(Company);
        return Language != other.Language
            && employer.Length > 0 && employer == PostingFingerprint.Employer(other.Company)
            && Town is not null && Town == other.Town
            && Day is not null && Day == other.Day
            && Trades.Intersect(other.Trades).Any()
            && PostingContact.IsSame(Contact, other.Contact);
    }

    // La parution, sinon la date limite.
    private DateOnly? Day => PostedOn ?? Deadline;
}