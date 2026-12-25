using CvIa.Application.Admin.Queries.GetSupportAccountView;
using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Admin;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Admin.Commands.OpenSupportAccountView;

public sealed class OpenSupportAccountViewHandler(
    IQueryDispatcher queries,
    IAdminAuditRepository journal,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<OpenSupportAccountViewCommand, OpenSupportAccountViewResponse>
{
    public async Task<OpenSupportAccountViewResponse> Handle(OpenSupportAccountViewCommand command, CancellationToken cancellationToken)
    {
        var access = await queries.Send(new GetAccountAccessQuery(command.AccountId), cancellationToken);
        if (!access.Exists)
        {
            throw new AccountNotFound();
        }

        var admin = await queries.Send(new GetMeQuery(command.AdminId), cancellationToken);
        var view = await queries.Send(new GetSupportAccountViewQuery(command.AccountId, admin.UiLanguage), cancellationToken);
        await journal.Add(
            AdminAuditEntry.Record(
                ids.NewId(), command.AdminId, "support_view.opened", command.AccountId.ToString(), [], reason: null, clock.GetUtcNow()),
            cancellationToken);
        return new OpenSupportAccountViewResponse(view.Account, view.Balance, view.Movements, view.Payments, view.AiJobs);
    }
}