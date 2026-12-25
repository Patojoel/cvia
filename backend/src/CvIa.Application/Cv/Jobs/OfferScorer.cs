using CvIa.Application.Cv.Commands.SaveOfferGrid;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv.Jobs;

/// <summary>UC-094 : la grille d'une offre, lue une seule fois, et le score d'un CV sur cette grille. L'assistant juge, le domaine compte.</summary>
public sealed class OfferScorer(ICvAssistant assistant, IOfferGridRepository grids, ICommandDispatcher commands, TimeProvider clock)
{
    /// <summary>R1 : la grille gardée si la fiche n'a pas changé, sinon une nouvelle lecture.</summary>
    public async Task<OfferGrid> GridOf(Guid userId, Guid offerId, JobOfferSheet sheet, string cvLanguage, CancellationToken cancellationToken)
    {
        var hash = CvSourceHash.OfGrid(sheet);
        var known = await grids.FindOfOwner(userId, offerId, cancellationToken);
        if (known?.SourceHash == hash)
        {
            return known.Value;
        }

        var grid = OfferGridRules.Keep(await assistant.ReadGrid(RequestOf(sheet, cvLanguage), cancellationToken));
        if (grid.Demands.Count == 0)
        {
            throw new AiOutputRejected();
        }

        await commands.Send(new SaveOfferGridCommand(userId, offerId, new Assessed<OfferGrid>(hash, grid)), cancellationToken);
        return grid;
    }

    /// <summary><paramref name="questionsIn"/> : la langue des questions à poser sur ce qui manque ; <c>null</c> : aucune question.</summary>
    public async Task<OfferScore> Score(
        OfferGrid grid, JobOfferSheet sheet, CvDocument cv, string? questionsIn, OfferScore? before, CancellationToken cancellationToken)
    {
        var language = questionsIn ?? sheet.Language;
        var request = RequestOf(sheet, language) with { CvLanguage = CvLanguages.Of(cv, language) };
        var judgement = await assistant.Judge(cv, grid, request, withQuestions: questionsIn is not null, cancellationToken);
        return OfferScoring.Judge(grid, judgement, cv, clock.GetUtcNow(), before);
    }

    private static CvTailorRequest RequestOf(JobOfferSheet sheet, string language) =>
        new(sheet.Title, sheet.Company, sheet.Missions, sheet.Skills, sheet.Education, sheet.Experience, language) { CvLanguage = language };
}