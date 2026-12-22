using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

/// <summary>UC-035 : le CV global du compte, sa version (à renvoyer pour l'enregistrer) et son score.</summary>
/// <param name="Id">Identifiant du CV global.</param>
/// <param name="Document">Le contenu, section par section.</param>
/// <param name="Version">Version lue, attendue par <c>PUT /me/cv</c>.</param>
/// <param name="UpdatedAt">Dernier enregistrement.</param>
/// <param name="Score">Note sur 100 et 3 à 5 conseils (codes).</param>
public sealed record GlobalCvReadModel(Guid Id, CvDocument Document, int Version, DateTimeOffset UpdatedAt, CvScoreReadModel Score);

/// <summary>Note sur 100 et conseils, du plus rentable au moins rentable.</summary>
public sealed record CvScoreReadModel(int Value, IReadOnlyList<string> Tips);