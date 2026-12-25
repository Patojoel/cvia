using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Calls;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>UC-082 : la retouche scénarisée, dont chaque appel est rapporté.</summary>
internal sealed class ReportedPhotoRetoucher(IPhotoRetoucher inner, IAiCallLog calls, IActivePrompts prompts) : IPhotoRetoucher
{
    public Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken) =>
        ScriptedCalls.Report(
            calls, prompts, AiActions.PhotoRetouch, PromptFamily.PhotoRetouch,
            () => inner.Retouch(photo, attire, cancellationToken), cancellationToken);
}