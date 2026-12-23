namespace CvIa.Application.JobOffers.Commands.SubmitJobOffer;

/// <summary>
/// L'offre en lecture, à suivre par <c>GET /me/job-offers/{id}</c> (ou par la tâche <c>GET /me/ai-jobs/{jobId}</c>). <see cref="JobId"/> est
/// <c>null</c> quand un lien déjà lu est réutilisé (UC-052 R5) : l'offre est prête tout de suite.
/// </summary>
public sealed record SubmitJobOfferResponse(Guid OfferId, Guid? JobId);