using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class ProjectDescriptionNotFound()
    : NotFoundError("PROJECT_DESCRIPTION_NOT_FOUND", "Cette proposition n'existe pas.");