using CvIa.Application.Cv.Commands.SaveJobChoices;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SuggestJobChoices;

/// <summary>
/// UC-093 R5 : déjà demandé pour ce métier, ce pays et cette langue, la réponse gardée ; sinon l'assistant (qui ne reçoit que le métier, le
/// pays et la langue, R6), filtré par <see cref="JobChoicesRules.Keep"/>, puis gardé pour les suivants.
/// </summary>
public sealed class SuggestJobChoicesHandler(
    IJobChoicesRepository choices, ICvAssistant assistant, IQueryDispatcher queries, ICommandDispatcher commands)
    : ICommandHandler<SuggestJobChoicesCommand, SuggestJobChoicesResponse>
{
    public async Task<SuggestJobChoicesResponse> Handle(SuggestJobChoicesCommand command, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(command.UserId), cancellationToken);
        if (JobChoicesRules.SubjectOf(me.CountryCode, command.Language, command.Title) is not { } subject)
        {
            return ResponseOf(JobChoices.None);
        }

        // Relue par les mêmes règles : une ligne gardée avant un filtre plus strict ne ressort pas.
        if (await choices.Find(subject, cancellationToken) is { } known && JobChoicesRules.Keep(known) is { IsEmpty: false } usable)
        {
            return ResponseOf(usable);
        }

        var kept = JobChoicesRules.Keep(await assistant.SuggestForJob(subject, cancellationToken));
        if (!kept.IsEmpty)
        {
            await commands.Send(new SaveJobChoicesCommand(subject, kept), cancellationToken);
        }

        return ResponseOf(kept);
    }

    private static SuggestJobChoicesResponse ResponseOf(JobChoices choices) => new(choices.Tasks, choices.Skills, choices.Degrees);
}