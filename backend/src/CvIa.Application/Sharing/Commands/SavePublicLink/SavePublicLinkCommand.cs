using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Commands.SavePublicLink;

/// <summary>UC-100 : ouvre le lien public d'une page, ou change ce qu'il montre. L'id vient du front ; <paramref name="Kind"/> : cv ou portfolio ; <paramref name="TailoredCvId"/> : un CV adapté, sinon le CV global.</summary>
public sealed record SavePublicLinkCommand(Guid UserId, Guid LinkId, string Kind, Guid? TailoredCvId, bool ShowsPhone) : ICommand<SavePublicLinkResponse>, IRetriedOnConcurrencyConflict;