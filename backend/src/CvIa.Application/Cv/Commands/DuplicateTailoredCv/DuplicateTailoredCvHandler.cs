using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.DuplicateTailoredCv;

/// <summary>La copie est indépendante : un INSERT strict (id déjà pris : 409). Même contenu, même offre : son score est copié (UC-094).</summary>
public sealed class DuplicateTailoredCvHandler(
    ITailoredCvRepository tailoredCvs, ICvAssessmentRepository<TailoredCvScore> assessments, TimeProvider clock)
    : ICommandHandler<DuplicateTailoredCvCommand, DuplicateTailoredCvResponse>
{
    /// <summary>Au-delà, plus de copie gratuite : le compte garderait sans limite des documents qu'il faut stocker et exporter (UC-107).</summary>
    public const int MaxTailoredCvs = 200;

    public async Task<DuplicateTailoredCvResponse> Handle(DuplicateTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var source = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (await tailoredCvs.CountOfOwner(command.UserId, cancellationToken) >= MaxTailoredCvs)
        {
            throw new TailoredCvCopiesLimit();
        }

        var now = clock.GetUtcNow();
        var copy = source.Duplicate(command.CopyId, now);
        await tailoredCvs.Save(copy, cancellationToken);
        if ((await assessments.FindOfOwner(command.UserId, source.Id, cancellationToken))?.Result is { } score)
        {
            var assessment = new CvAssessment<TailoredCvScore>(copy.Id, command.UserId);
            assessment.Fill(score.SourceHash, score.Value, now);
            await assessments.Save(assessment, cancellationToken);
        }

        return new DuplicateTailoredCvResponse(copy.Id);
    }
}