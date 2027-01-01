using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobCatalog.Jobs;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;

/// <summary>Une tâche gratuite au compte de l'administrateur, une seule à la fois par source.</summary>
public sealed class RequestJobSourceTrialHandler(
    IJobSourceRepository sources,
    IJobSourceTrialRepository trials,
    IAiJobRepository jobs,
    IRobotsFile robots,
    JobCatalogLimits limits,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestJobSourceTrialCommand, RequestJobSourceTrialResponse>
{
    public async Task<RequestJobSourceTrialResponse> Handle(RequestJobSourceTrialCommand command, CancellationToken cancellationToken)
    {
        await trials.LockSource(command.SourceId, cancellationToken);
        if (await jobs.FindByKey(command.AdminId, command.IdempotencyKey, cancellationToken) is { } known)
        {
            var trial = known.Kind == AiJobKinds.SourceTrial ? await trials.FindByJob(known.Id, cancellationToken) : null;
            return trial?.SourceId == command.SourceId
                ? new RequestJobSourceTrialResponse(known.Id)
                : throw new AiJobKeyReused();
        }

        var source = await sources.Get(command.SourceId, cancellationToken);
        if (!robots.IsOn)
        {
            throw new JobSiteReadingOff();
        }

        var readiness = source.Readiness;
        if (source.Step == SourceSteps.Discarded || readiness.RefusesTrial)
        {
            throw new JobSourceReadingRefused();
        }

        if (readiness.Missing.Count > 0)
        {
            throw new JobSourceNotReady();
        }

        if (await trials.IsRunning(source.Id, cancellationToken))
        {
            throw new JobSourceTrialRunning();
        }

        var now = clock.GetUtcNow();
        var (count, oldest) = await trials.LockRequestedSince(now.AddDays(-1), cancellationToken);
        if (count >= limits.MaxTrialsPerDay)
        {
            throw new JobSourceTrialLimit((int)Math.Ceiling((oldest!.Value.AddDays(1) - now).TotalSeconds));
        }

        var input = JsonSerializer.SerializeToUtf8Bytes(new TrialInput(source.Id, source.Access.Revision));
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.AdminId, AiJobKinds.SourceTrial, Credits: 0, command.IdempotencyKey, new AiJobInput("application/json", input)),
            cancellationToken);
        await trials.Add(new JobSourceTrial(job.JobId, source.Id, source.Access.Revision, now), cancellationToken);
        return new RequestJobSourceTrialResponse(job.JobId);
    }
}