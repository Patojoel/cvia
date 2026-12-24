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
/// les lignes (R5), assemble (<see cref="TailoringRules"/>), refuse un CV presque inchangé (R8), puis calcule le score avant et après.
/// </summary>
public sealed class CvTailoring(
    ICvAssistant assistant, IOfferComparisonRepository comparisons, IQueryDispatcher queries, ICommandDispatcher commands)
{
    private const int MaxDemands = 12;

    public async Task<TailoredCvContent> Tailor(
        Guid userId, Guid tailoredCvId, CvDocument global, Guid offerId, string language, CancellationToken cancellationToken)
    {
        var sheet = await TailoredCvScores.SheetOf(queries, userId, offerId, cancellationToken);
        var comparison = await comparisons.FindOfOwner(userId, offerId, cancellationToken);
        var context = ContextOf(sheet, comparison) with { IsTranslated = CvLanguages.Of(global, language) != language };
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
        var before = comparison?.WithoutAnswers(global) ?? global;
        return new TailoredCvContent(result.Document, language, TailoredCvScores.Of(sheet, before), TailoredCvScores.Of(sheet, result.Document))
        {
            Source = new TailoredCvSource(global, result.Changes),
        };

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

    /// <summary>Sans comparaison (UC-063, ou assistant en panne), les demandes sont les compétences et les missions de la fiche.</summary>
    private static TailoringContext ContextOf(JobOfferSheet sheet, OfferComparison? comparison) =>
        comparison?.Demands is { Count: > 0 } demands
            ? new TailoringContext(sheet.Title, demands.Select(d => d.Label).ToList(), comparison.Absent, comparison.Confirmed)
            : new TailoringContext(sheet.Title, sheet.Skills.Concat(sheet.Missions).Take(MaxDemands).ToList(), comparison?.Absent ?? [], comparison?.Confirmed ?? []);
}