using CvIa.Application.Cv.Commands.SaveTailoringProgress;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv.Jobs;

/// <summary>
/// UC-069 (et UC-063) : fait réécrire le CV étape par étape (profil, parcours, atouts), note chaque étape terminée pour l'écran (R9), fait relire
/// les lignes (R5), assemble (<see cref="TailoringRules"/>), refuse un CV presque inchangé (R8), puis fait noter le CV avant et après sur la même
/// grille (UC-094 R7).
/// </summary>
public sealed class CvTailoring(
    ICvAssistant assistant, IOfferComparisonRepository comparisons, OfferScorer scorer, IQueryDispatcher queries, ICommandDispatcher commands)
{
    public async Task<TailoredCvResult> Tailor(
        Guid userId, Guid tailoredCvId, CvDocument global, Guid offerId, string language, CancellationToken cancellationToken)
    {
        var sheet = await OfferSheets.SheetOf(queries, userId, offerId, cancellationToken);
        var comparison = await comparisons.FindOfOwner(userId, offerId, cancellationToken);
        var grid = await scorer.GridOf(userId, offerId, sheet, CvLanguages.Of(global, language), cancellationToken);
        var context = ContextOf(sheet, grid, comparison) with
        {
            IsTranslated = CvLanguages.Of(global, language) != language,
            AskedLinks = sheet.AskedSites,
        };
        var request = new CvTailorRequest(sheet.Title, sheet.Company, sheet.Missions, sheet.Skills, sheet.Education, sheet.Experience, language)
        {
            Demands = context.Demands,
            Absent = context.Absent,
        };

        var written = new WrittenCv(await assistant.TailorProfile(global, request, cancellationToken), []);
        await SaveStep(TailoringSteps.Profile);
        written = written with { Lines = await assistant.TailorLines(global, TailoringSteps.Experiences, request, cancellationToken) };
        await SaveStep(TailoringSteps.Experiences);
        written = written with { Lines = [.. written.Lines, .. await assistant.TailorLines(global, TailoringSteps.Skills, request, cancellationToken)] };
        await SaveStep(TailoringSteps.Skills);

        var claims = TailoringRules.Claims(global, written, sheet.Title);
        if (claims.Count > 0)
        {
            written = TailoringRules.Correct(written, await assistant.CheckLines(claims, language, cancellationToken));
        }

        var result = Assemble();
        TailoringRules.EnsureAdapted(result);
        var score = await Score();
        return new TailoredCvResult(
            new TailoredCvContent(result.Document, language, score?.Value.Before?.Value(), score?.Value.After.Value())
            {
                Source = new TailoredCvSource(global, result.Changes),
            },
            score);

        // Le CV est écrit et payé : un score que l'IA ne donne pas ne le fait pas échouer, il se demandera à l'ouverture (UC-094 R9).
        async Task<Assessed<TailoredCvScore>?> Score()
        {
            try
            {
                var isCompared = comparison?.Score is not null && comparison.SourceHash == CvSourceHash.OfComparison(sheet, global);
                var before = isCompared ? comparison!.Score! : await scorer.Score(grid, sheet, global, questionsIn: null, before: null, cancellationToken);
                var known = isCompared ? before.With(comparison!.Answers) : before;
                var after = await scorer.Score(grid, sheet, result.Document, questionsIn: null, known, cancellationToken);
                return new Assessed<TailoredCvScore>(CvSourceHash.OfTailoredCv(sheet, result.Document), new TailoredCvScore(before, after));
            }
            catch (Exception error) when (error is AiUnavailable or AiOutputRejected)
            {
                return null;
            }
        }

        Task SaveStep(string step) =>
            commands.Send(new SaveTailoringProgressCommand(userId, tailoredCvId, step), cancellationToken);

        TailoringResult Assemble()
        {
            var assembled = TailoringRules.Assemble(global, written, context);
            try
            {
                CvDocumentRules.Validate(assembled.Document);
            }
            catch (CvDocumentInvalid)
            {
                throw new AiOutputRejected();
            }

            return assembled;
        }
    }

    /// <summary>Sans comparaison (UC-063, ou assistant en panne), les demandes sont celles de la grille.</summary>
    private static TailoringContext ContextOf(JobOfferSheet sheet, OfferGrid grid, OfferComparison? comparison) =>
        comparison?.Demands is { Count: > 0 } demands
            ? new TailoringContext(sheet.Title, demands.Select(d => d.Label).ToList(), comparison.Absent, comparison.Confirmed)
            : new TailoringContext(sheet.Title, grid.Demands.Select(d => d.Label).ToList(), comparison?.Absent ?? [], comparison?.Confirmed ?? []);
}

/// <summary>Un CV adapté prêt à enregistrer, et son score s'il a pu être calculé.</summary>
public sealed record TailoredCvResult(TailoredCvContent Content, Assessed<TailoredCvScore>? Score);