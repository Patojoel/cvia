using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications;

/// <summary>Ce que le candidat a relu et envoie : le canal, le destinataire et le message.</summary>
public sealed record ApplicationContent(ApplicationChannel Channel, string Recipient, string Subject, string Body)
{
    // Destinataire et message sont des données personnelles : ils ne sortent pas dans un journal.
    public override string ToString() => nameof(ApplicationContent);
}

/// <summary>La candidature et son envoi, une fois partis.</summary>
public sealed record ApplicationSentResponse(Guid ApplicationId, Guid SendId);