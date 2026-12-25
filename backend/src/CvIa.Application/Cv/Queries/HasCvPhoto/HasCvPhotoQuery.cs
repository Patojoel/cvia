using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.HasCvPhoto;

/// <summary>Le compte a-t-il une photo de CV ? Sans la lire.</summary>
public sealed record HasCvPhotoQuery(Guid UserId) : IQuery<bool>;