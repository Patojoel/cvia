using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Calls;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>UC-082 : l'assistant scénarisé, dont chaque appel est rapporté.</summary>
internal sealed class ReportedCvAssistant(ICvAssistant inner, IAiCallLog calls, IActivePrompts prompts) : ICvAssistant
{
    public Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken) =>
        Report(AiActions.Rewrite, () => inner.Rewrite(text, kind, language, cancellationToken), cancellationToken);

    public Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) =>
        Report(AiActions.Transcribe, () => inner.Transcribe(audio, contentType, language, cancellationToken), cancellationToken);

    public Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken) =>
        Report(AiActions.Read, () => inner.Read(source, cancellationToken), cancellationToken);

    public Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken) =>
        Report(AiActions.Compose, () => inner.Compose(answers, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken) =>
        Report(AiActions.Improve, () => inner.Improve(cv, request, cancellationToken), cancellationToken);

    public Task<JobChoices> SuggestForJob(JobChoicesSubject subject, CancellationToken cancellationToken) =>
        Report(AiActions.JobChoices, () => inner.SuggestForJob(subject, cancellationToken), cancellationToken);

    public Task<OfferGrid> ReadGrid(CvTailorRequest request, CancellationToken cancellationToken) =>
        Report(AiActions.OfferGrid, () => inner.ReadGrid(request, cancellationToken), cancellationToken);

    public Task<OfferJudgement> Judge(
        CvDocument cv, OfferGrid grid, CvTailorRequest request, bool withQuestions, CancellationToken cancellationToken) =>
        Report(AiActions.OfferJudge, () => inner.Judge(cv, grid, request, withQuestions, cancellationToken), cancellationToken);

    public Task<CvReview> Review(CvDocument cv, CancellationToken cancellationToken) =>
        Report(AiActions.Review, () => inner.Review(cv, cancellationToken), cancellationToken);

    public Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken) =>
        Report(AiActions.TailorProfile, () => inner.TailorProfile(cv, request, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken) =>
        Report(
            step == TailoringSteps.Experiences ? AiActions.TailorExperiences : AiActions.TailorSkills,
            () => inner.TailorLines(cv, step, request, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<WrittenCorrection>> CheckLines(
        IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken) =>
        Report(AiActions.TailorCheck, () => inner.CheckLines(claims, language, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<OfferFitVerdict>> RankOffers(
        CvDocument cv, IReadOnlyList<OfferBrief> offers, string language, string countryCode, CancellationToken cancellationToken) =>
        Report(AiActions.RankOffers, () => inner.RankOffers(cv, offers, language, countryCode, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<TranslatedText>> Translate(
        IReadOnlyList<TranslatableText> texts, string language, CancellationToken cancellationToken) =>
        Report(AiActions.Translate, () => inner.Translate(texts, language, cancellationToken), cancellationToken);

    public Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken) =>
        Report(AiActions.Letter, () => inner.Letter(cv, request, cancellationToken), cancellationToken);

    public Task<WrittenOfferMessage> Message(CvDocument cv, CoverLetterRequest request, bool isEmail, CancellationToken cancellationToken) =>
        Report(AiActions.Message, () => inner.Message(cv, request, isEmail, cancellationToken), cancellationToken);

    public Task<string> DescribeProject(ProjectNotes notes, string language, CancellationToken cancellationToken) =>
        Report(AiActions.DescribeProject, () => inner.DescribeProject(notes, language, cancellationToken), cancellationToken);

    private Task<T> Report<T>(string action, Func<Task<T>> call, CancellationToken cancellationToken) =>
        ScriptedCalls.Report(calls, prompts, action, PromptFamily.CvAssistant, call, cancellationToken);
}