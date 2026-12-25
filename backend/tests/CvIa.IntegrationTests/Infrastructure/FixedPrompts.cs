using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Les consignes telles qu'écrites, sans base ; <see cref="Use"/> impose une autre version.</summary>
internal sealed class FixedPrompts : IActivePrompts
{
    public PromptVersion? Use { get; set; }

    public Task<PromptVersion> For(string family, CancellationToken cancellationToken) => Task.FromResult(Use ?? PromptVersion.AsWritten(
        family switch
        {
            PromptFamily.CvAssistant => "cv-assistant/v8",
            PromptFamily.JobOfferReader => "job-offer-reader/v2",
            _ => "photo-retouch/v1",
        }));

    public Task<IReadOnlyDictionary<string, string>> Snapshot(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
}