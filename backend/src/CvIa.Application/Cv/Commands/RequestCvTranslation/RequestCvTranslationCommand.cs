using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestCvTranslation;

/// <summary>
/// UC-097 : traduire un CV dans l'autre langue, pour 2 crédits. <paramref name="SourceCvId"/> : un CV adapté du compte ; <c>null</c> : le CV
/// global. La traduction est un nouveau CV, dont l'id (<paramref name="TranslationId"/>) vient du front.
/// </summary>
public sealed record RequestCvTranslationCommand(Guid UserId, Guid TranslationId, Guid? SourceCvId, string Language, string IdempotencyKey)
    : ICommand<RequestCvTranslationResponse>;