using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.HasGlobalCv;

/// <summary>Le compte a-t-il un CV global ?</summary>
public sealed record HasGlobalCvQuery(Guid UserId) : IQuery<bool>;