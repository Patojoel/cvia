using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Commands.FailAiJob;
using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Commands.SaveCoverLetter;
using CvIa.Application.Cv.Commands.SaveCvImport;
using CvIa.Application.Cv.Commands.SaveCvImprovement;
using CvIa.Application.Cv.Commands.SavePhotoRetouch;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Cv;

/// <summary>
/// PRD R8 : une tâche en échec a rendu ses crédits. Si son résultat arrive quand même (deux serveurs sur la même tâche), il n'est ni
/// enregistré ni débité.
/// </summary>
public sealed class PaidResultAfterRefundTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly InMemoryAiJobRepository _jobs = new();
    private readonly CvResults _results = new();
    private readonly HandlersCommandDispatcher _commands = new();
    private readonly FakeTimeProvider _clock = new(Now);

    public PaidResultAfterRefundTests() => _commands.Register(new CompleteAiJobHandler(_jobs, _commands, _clock));

    /// <summary>Une tâche gratuite ici, pour ne pas dépendre des crédits : la règle porte sur sa fin.</summary>
    private async Task<Guid> AFailedJob()
    {
        var job = AiJob.Request(Guid.CreateVersion7(), UserId, AiJobKinds.CvImport, reservationId: null, "key-1", Now);
        _jobs.Has([job]);
        await new FailAiJobHandler(_jobs, _commands, _clock).Handle(new FailAiJobCommand(UserId, job.Id, "AI_FAILED"), None);
        return job.Id;
    }

    [Fact]
    public async Task The_cv_read_in_a_file_is_not_kept()
    {
        var jobId = await AFailedJob();

        await new SaveCvImportHandler(_results, _commands, _clock).Handle(new SaveCvImportCommand(UserId, jobId, ACvDocument.Complete()), None);

        AssertNothingKept();
    }

    [Fact]
    public async Task The_improvements_are_not_kept()
    {
        var jobId = await AFailedJob();

        await new SaveCvImprovementHandler(_results, _commands, _clock)
            .Handle(new SaveCvImprovementCommand(UserId, jobId, [], [ACvDocument.Complete()]), None);

        AssertNothingKept();
    }

    [Fact]
    public async Task The_retouched_photo_is_not_kept()
    {
        var jobId = await AFailedJob();
        _results.Photo = CvPhoto.Restore(UserId, CvImage.Of(CvPhotoTests.Jpeg()), Now, null, usesRetouched: false, version: 1);

        await new SavePhotoRetouchHandler(_results, _commands, _clock)
            .Handle(new SavePhotoRetouchCommand(UserId, jobId, 1, CvPhotoTests.Jpeg(2)), None);

        AssertNothingKept();
    }

    [Fact]
    public async Task The_letter_is_not_kept()
    {
        var jobId = await AFailedJob();
        var letter = CoverLetter.Request(Guid.CreateVersion7(), UserId, jobId, "administrative", Now);
        _results.Letter = letter;

        await new SaveCoverLetterHandler(_results, _commands, _clock)
            .Handle(new SaveCoverLetterCommand(UserId, letter.Id, jobId, "Madame, Monsieur,"), None);

        AssertNothingKept();
    }

    [Fact]
    public async Task The_cv_written_from_the_answers_is_not_created_and_the_draft_stays()
    {
        var jobId = await AFailedJob();

        var response = await new CreateGlobalCvFromDraftHandler(_results, _results, _commands, new SequentialIdGenerator(), _clock)
            .Handle(new CreateGlobalCvFromDraftCommand(UserId, jobId, ACvDocument.Complete()), None);

        Assert.Null(response.GlobalCvId);
        AssertNothingKept();
    }

    [Fact]
    public async Task The_result_of_a_pending_job_is_kept()
    {
        var job = AiJob.Request(Guid.CreateVersion7(), UserId, AiJobKinds.CvImport, reservationId: null, "key-2", Now);
        _jobs.Has([job]);

        await new SaveCvImportHandler(_results, _commands, _clock).Handle(new SaveCvImportCommand(UserId, job.Id, ACvDocument.Complete()), None);

        Assert.Equal(1, _results.Writes);
        Assert.Equal(AiJobStatus.Succeeded, job.Status);
    }

    private void AssertNothingKept()
    {
        Assert.Equal(0, _results.Writes);
        Assert.DoesNotContain(_commands.Sent, command => command is DebitReservedCreditsCommand);
    }

    /// <summary>Compte ce qui serait écrit en base.</summary>
    private sealed class CvResults : ICvImportRepository, ICvImprovementRepository, ICvPhotoRepository, ICoverLetterRepository, IGlobalCvRepository, ICvDraftRepository
    {
        public int Writes { get; private set; }

        public CvPhoto? Photo { get; set; }

        public CoverLetter? Letter { get; set; }

        public Task Add(CvImport import, CancellationToken cancellationToken) => Write();

        public Task Add(CvImprovement improvement, CancellationToken cancellationToken) => Write();

        public Task Save(CvPhoto photo, CancellationToken cancellationToken) => Write();

        public Task Save(CoverLetter letter, CancellationToken cancellationToken) => Write();

        public Task Save(GlobalCv cv, CancellationToken cancellationToken) => Write();

        public Task Save(CvDraft draft, CancellationToken cancellationToken) => Write();

        public Task Delete(CvPhoto photo, CancellationToken cancellationToken) => Write();

        public Task Delete(GlobalCv cv, CancellationToken cancellationToken) => Write();

        public Task Delete(Guid userId, CancellationToken cancellationToken) => Write();

        public Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken) => Write();

        public Task<bool> Exists(Guid userId, CancellationToken cancellationToken) => Task.FromResult(false);

        Task<CvImport?> ICvImportRepository.Find(Guid userId, Guid importId, CancellationToken cancellationToken) => Task.FromResult<CvImport?>(null);

        Task<CvPhoto?> ICvPhotoRepository.Find(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Photo);

        Task<CvDraft?> ICvDraftRepository.Find(Guid userId, CancellationToken cancellationToken) => Task.FromResult<CvDraft?>(null);

        Task<CoverLetter?> ICoverLetterRepository.FindOfOwner(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken) =>
            Task.FromResult(Letter);

        Task<GlobalCv?> IGlobalCvRepository.FindOfOwner(Guid userId, CancellationToken cancellationToken) => Task.FromResult<GlobalCv?>(null);

        public Task<CoverLetterVersion?> FindVersion(Guid userId, Guid tailoredCvId, Guid versionId, CancellationToken cancellationToken) =>
            Task.FromResult<CoverLetterVersion?>(null);

        private Task Write()
        {
            Writes++;
            return Task.CompletedTask;
        }
    }
}