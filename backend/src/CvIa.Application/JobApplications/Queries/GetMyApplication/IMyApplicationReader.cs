namespace CvIa.Application.JobApplications.Queries.GetMyApplication;

/// <summary>Port de lecture d'une candidature (candidature, fiche de l'offre, envois et messages, étapes : SQL pur).</summary>
public interface IMyApplicationReader
{
    Task<ApplicationRow?> Find(Guid userId, Guid applicationId, CancellationToken cancellationToken);
}

/// <summary>Les lignes lues, avant toute déduction.</summary>
public sealed record ApplicationRow(
    Guid Id,
    Guid OfferId,
    Guid? TailoredCvId,
    string Title,
    string Company,
    string Location,
    DateOnly? Deadline,
    string Note,
    int Version,
    IReadOnlyList<ApplicationSendReadModel> Sends,
    IReadOnlyList<ApplicationStepReadModel> Steps);