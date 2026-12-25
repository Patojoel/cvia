using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>Un message absent et celui d'un autre compte se répondent pareil.</summary>
public sealed class WrittenMessageNotFound() : NotFoundError("WRITTEN_MESSAGE_NOT_FOUND", "Ce message n'existe pas.");