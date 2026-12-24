using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvChoices;

/// <summary>UC-039 : les réponses proposées pour écrire son CV, dans la langue du CV (fr ou en).</summary>
public sealed record GetMyCvChoicesQuery(Guid UserId, string Language) : IQuery<CvChoicesReadModel>;