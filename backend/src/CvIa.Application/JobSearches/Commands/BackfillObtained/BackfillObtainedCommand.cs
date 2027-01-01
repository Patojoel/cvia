using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.BackfillObtained;

/// <summary>Un lot d'offres données avant la table des annonces obtenues (UC-121 R12), après <paramref name="After"/>.</summary>
public sealed record BackfillObtainedCommand(bool FromAlerts, Guid After) : ICommand<BackfillObtainedResponse>;