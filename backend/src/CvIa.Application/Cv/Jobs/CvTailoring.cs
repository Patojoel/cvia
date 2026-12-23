using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>
/// UC-060 (et UC-063) : fait adapter un CV global à la fiche de l'offre, reprend ses faits (R3), vérifie le document, puis calcule le score
/// avant et après (CVA-03). Une sortie qui invente ou invalide : <see cref="AiOutputRejected"/> (nouvelle tentative, puis remboursement).
/// </summary>
public sealed class CvTailoring(ICvAssistant assistant, IQueryDispatcher queries)
{
    public async Task<TailoredCvContent> Tailor(Guid userId, CvDocument global, Guid offerId, string language, CancellationToken cancellationToken)
    {
        var sheet = await TailoredCvScores.SheetOf(queries, userId, offerId, cancellationToken);
        var proposal = await assistant.Tailor(
            global,
            new CvTailorRequest(sheet.Title, sheet.Company, sheet.Missions, sheet.Skills, sheet.Education, sheet.Experience, language),
            cancellationToken);
        var document = TailoredCvRules.KeepFacts(global, proposal);
        try
        {
            document = CvDocumentRules.Validate(document);
        }
        catch (CvDocumentInvalid)
        {
            throw new AiOutputRejected();
        }

        return new TailoredCvContent(document, language, TailoredCvScores.Of(sheet, global), TailoredCvScores.Of(sheet, document));
    }
}