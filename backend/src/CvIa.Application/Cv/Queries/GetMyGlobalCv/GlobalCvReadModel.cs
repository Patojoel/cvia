using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

/// <summary>UC-035 : le CV global du compte, et sa version (à renvoyer pour l'enregistrer).</summary>
/// <param name="Id">Identifiant du CV global.</param>
/// <param name="Document">Le contenu, section par section.</param>
/// <param name="Version">Version lue, attendue par <c>PUT /me/cv</c>.</param>
/// <param name="UpdatedAt">Dernier enregistrement.</param>
public sealed record GlobalCvReadModel(Guid Id, CvDocument Document, int Version, DateTimeOffset UpdatedAt);