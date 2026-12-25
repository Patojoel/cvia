using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.GetPublicPhoto;

/// <summary>UC-100 : la photo du candidat, si sa mise en page la montre.</summary>
public sealed record GetPublicPhotoQuery(string Token) : IQuery<CvPhotoImage>;