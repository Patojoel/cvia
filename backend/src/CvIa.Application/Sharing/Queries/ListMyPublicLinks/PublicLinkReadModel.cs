namespace CvIa.Application.Sharing.Queries.ListMyPublicLinks;

/// <summary>
/// UC-100 : un lien ouvert. <see cref="Kind"/> : <c>cv</c> ou <c>portfolio</c> ; <see cref="TailoredCvId"/> et <see cref="Title"/> : le CV
/// adapté montré, sinon <c>null</c>. Le front compose l'adresse avec <see cref="Token"/>.
/// </summary>
public sealed record PublicLinkReadModel(
    Guid Id, string Kind, Guid? TailoredCvId, string? Title, string Token, bool ShowsPhone, DateTimeOffset CreatedAt);

public interface IMyPublicLinksReader
{
    Task<IReadOnlyList<PublicLinkReadModel>> List(Guid userId, CancellationToken cancellationToken);
}