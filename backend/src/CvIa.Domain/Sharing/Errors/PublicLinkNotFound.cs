using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Sharing.Errors;

public sealed class PublicLinkNotFound()
    : NotFoundError("PUBLIC_LINK_NOT_FOUND", "Ce lien n'existe pas ou n'est plus actif.");