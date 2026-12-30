using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobOffers.Commands.SaveJobOfferSheet;
using CvIa.Application.JobOffers.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.JobOffers.Jobs;

/// <summary>
/// UC-050 à UC-052 : récupère la page d'un lien (UC-052), fait lire l'offre, valide la fiche (R7 : hors bornes, nouvelle tentative puis échec), puis l'enregistre.
/// Pas une offre : refus métier <c>NOT_A_JOB_OFFER</c>, sans nouvelle tentative.
/// </summary>
public sealed class JobOfferReadExecutor(IJobOfferReader reader, IJobOfferPageFetcher pages, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.OfferRead;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<JobOfferReadInput>(input.Content, JobOfferReadInput.Json) ?? throw new AiOutputRejected();
        var page = request.Url is { } url ? await pages.Fetch(url, cancellationToken) : null;
        var text = page?.Text ?? request.Text;
        var sheet = await reader.Read(new JobOfferContent(text, request.Image, request.ImageContentType), cancellationToken);
        try
        {
            sheet = JobOfferSheetRules.Validate(sheet) with
            {
                Contact = JobOfferContacts.Keep(sheet.Contact, text, request.Url ?? request.PageUrl),
                // UC-108 R5 : sans IA, sur le texte brut ; l'offre y ajoute ce que sa fiche demande.
                AskedSites = CvLinkSites.AskedByAnnouncement(text),
            };
        }
        catch (JobOfferSheetInvalid)
        {
            throw new AiOutputRejected();
        }

        await commands.Send(new SaveJobOfferSheetCommand(job.UserId, request.OfferId, job.Id, sheet, request.Url, page?.Url), cancellationToken);
    }
}