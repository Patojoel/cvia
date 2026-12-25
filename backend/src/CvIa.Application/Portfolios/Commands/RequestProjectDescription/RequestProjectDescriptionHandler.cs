using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Portfolios.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.RequestProjectDescription;

/// <summary>UC-102 R1 : réserve 1 crédit et lance la tâche <c>portfolio.describe</c>. Le même id renvoie la même demande.</summary>
public sealed class RequestProjectDescriptionHandler(IProjectDescriptionRepository descriptions, ICommandDispatcher commands)
    : ICommandHandler<RequestProjectDescriptionCommand, RequestProjectDescriptionResponse>
{
    public async Task<RequestProjectDescriptionResponse> Handle(RequestProjectDescriptionCommand command, CancellationToken cancellationToken)
    {
        if (await descriptions.FindOfOwner(command.UserId, command.DescriptionId, cancellationToken) is { } existing)
        {
            return new RequestProjectDescriptionResponse(existing.Id, existing.JobId, PortfolioRules.DescriptionCredits);
        }

        var input = new ProjectDescriptionInput(command.DescriptionId, command.Title, command.Role, command.Notes, command.Language);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.PortfolioDescribe,
                PortfolioRules.DescriptionCredits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, ProjectDescriptionInput.Json))),
            cancellationToken);
        var description = ProjectDescription.Request(command.DescriptionId, command.UserId, job.JobId);
        await descriptions.Save(description, cancellationToken);
        return new RequestProjectDescriptionResponse(description.Id, job.JobId, PortfolioRules.DescriptionCredits);
    }
}