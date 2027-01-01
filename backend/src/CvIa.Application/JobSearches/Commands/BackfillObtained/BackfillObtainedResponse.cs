namespace CvIa.Application.JobSearches.Commands.BackfillObtained;

/// <param name="Next">Le point de départ du lot suivant ; vide quand tout est lu.</param>
/// <param name="Added">Les empreintes ajoutées : une offre déjà reprise n'en ajoute pas.</param>
/// <param name="Skipped">Les offres sans pays connu.</param>
public sealed record BackfillObtainedResponse(Guid? Next, int Added, int Skipped);