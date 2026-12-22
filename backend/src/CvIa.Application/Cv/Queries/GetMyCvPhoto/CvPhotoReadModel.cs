namespace CvIa.Application.Cv.Queries.GetMyCvPhoto;

/// <summary>UC-040, UC-046 : l'état de la photo, sans l'image (lue par <c>GET /me/cv/photo/{variant}</c>).</summary>
/// <param name="UploadedAt">Envoi de l'originale ; change à chaque nouvelle photo (sert à rafraîchir l'image affichée).</param>
/// <param name="HasRetouch">Une retouche existe pour cette photo.</param>
/// <param name="UsesRetouched">Le CV montre la retouche plutôt que l'originale.</param>
public sealed record CvPhotoReadModel(DateTimeOffset UploadedAt, bool HasRetouch, bool UsesRetouched);