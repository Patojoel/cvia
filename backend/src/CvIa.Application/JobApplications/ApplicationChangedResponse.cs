namespace CvIa.Application.JobApplications;

/// <summary>La candidature après un changement : sa nouvelle version (à renvoyer pour écrire la note) et son étape.</summary>
public sealed record ApplicationChangedResponse(Guid Id, int Version, string Stage);