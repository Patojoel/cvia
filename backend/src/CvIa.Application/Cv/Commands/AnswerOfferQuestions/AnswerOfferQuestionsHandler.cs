using CvIa.Application.Cv.Commands.EditGlobalCv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.AnswerOfferQuestions;

/// <summary>
/// UC-068 R3 à R6 : refuse une comparaison dépassée (R10), garde les réponses et fait entrer les oui dans le CV global (commande imbriquée : même transaction). La comparaison vaut
/// alors pour le CV enrichi, elle n'est pas à refaire.
/// </summary>
public sealed class AnswerOfferQuestionsHandler(
    IOfferComparisonRepository comparisons, IGlobalCvRepository globalCvs, IQueryDispatcher queries, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<AnswerOfferQuestionsCommand, AnswerOfferQuestionsResponse>
{
    public async Task<AnswerOfferQuestionsResponse> Handle(AnswerOfferQuestionsCommand command, CancellationToken cancellationToken)
    {
        var sheet = await TailoredCvScores.SheetOf(queries, command.UserId, command.OfferId, cancellationToken);
        var comparison = await comparisons.FindOfOwner(command.UserId, command.OfferId, cancellationToken) ?? throw new OfferComparisonNotReady();
        if (comparison.Demands is null)
        {
            throw new OfferComparisonNotReady();
        }

        var global = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        if (comparison.SourceHash != OfferComparisonSource.HashOf(sheet, global.Document))
        {
            throw new OfferComparisonOutdated();
        }

        var added = comparison.Answer(command.Answers, global.Document, clock.GetUtcNow());
        var enriched = OfferComparison.AddAnswersTo(global.Document, added);
        var isEnriched = enriched != global.Document;
        if (isEnriched)
        {
            await commands.Send(new EditGlobalCvCommand(command.UserId, enriched, global.Version), cancellationToken);
        }

        comparison.Follow(OfferComparisonSource.HashOf(sheet, enriched));
        await comparisons.Save(comparison, cancellationToken);
        return new AnswerOfferQuestionsResponse(command.OfferId, isEnriched);
    }
}