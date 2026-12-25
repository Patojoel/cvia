using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>Aucun fournisseur IA choisi (question ouverte du PRD) : toute action IA répond <c>AI_UNAVAILABLE</c>.</summary>
internal sealed class UnavailableCvAssistant : ICvAssistant
{
    public Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<JobChoices> SuggestForJob(JobChoicesSubject subject, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<IReadOnlyList<OfferDemandProposal>> Compare(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<IReadOnlyList<WrittenCorrection>> CheckLines(IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken) => throw new AiUnavailable();
}