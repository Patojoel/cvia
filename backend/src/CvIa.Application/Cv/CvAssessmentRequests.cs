using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv;

/// <summary>Ce qu'une tâche de score garde de la demande : le CV à noter.</summary>
public sealed record CvScoreInput(Guid CvId)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-094 et UC-095 : demande le score d'un CV. Déjà calculé, ou déjà en cours pour ce contenu : rien de plus. Sinon une tâche IA gratuite, 20 au
/// plus par compte et par genre sur 24 heures.
/// </summary>
public sealed class CvAssessmentRequests<T>(
    ICvAssessmentRepository<T> assessments, IAiJobRepository jobs, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    where T : class
{
    /// <summary>Rend la tâche en cours, ou <c>null</c> si le score est déjà là.</summary>
    public async Task<Guid?> Request(Guid userId, Guid cvId, string kind, string sourceHash, CancellationToken cancellationToken)
    {
        var assessment = await assessments.FindOfOwner(userId, cvId, cancellationToken);
        if (assessment?.IsReadyFor(sourceHash) == true)
        {
            return null;
        }

        if (assessment?.SourceHash == sourceHash && assessment.JobId is { } pending
            && (await jobs.Find(userId, pending, cancellationToken))?.Status == AiJobStatus.Pending)
        {
            return pending;
        }

        var now = clock.GetUtcNow();
        CvAssessmentRules.CheckDailyLimit(await jobs.CountSince(userId, kind, now - CvAssessmentRules.DailyWindow, cancellationToken));
        var job = await commands.Send(
            new RequestAiJobCommand(
                userId, kind, Credits: 0, $"score:{ids.NewId()}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new CvScoreInput(cvId), CvScoreInput.Json))),
            cancellationToken);
        assessment ??= new CvAssessment<T>(cvId, userId);
        assessment.Request(job.JobId, sourceHash, now);
        await assessments.Save(assessment, cancellationToken);
        return job.JobId;
    }
}