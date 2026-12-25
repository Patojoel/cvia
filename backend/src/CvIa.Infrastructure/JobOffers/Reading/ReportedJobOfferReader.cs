using CvIa.Application.Ai.Ports;
using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Ai.Calls;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>UC-082 : le lecteur scénarisé, dont chaque appel est rapporté.</summary>
internal sealed class ReportedJobOfferReader(IJobOfferReader inner, IAiCallLog calls, IActivePrompts prompts) : IJobOfferReader
{
    public Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken) =>
        ScriptedCalls.Report(
            calls, prompts, AiActions.OfferRead, PromptFamily.JobOfferReader,
            () => inner.Read(content, cancellationToken), cancellationToken);
}