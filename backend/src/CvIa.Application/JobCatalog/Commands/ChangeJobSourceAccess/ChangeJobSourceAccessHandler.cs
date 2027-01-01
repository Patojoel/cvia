using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobCatalog.Commands.ChangeJobSourceAccess;

public sealed class ChangeJobSourceAccessHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ChangeJobSourceAccessCommand, ChangeJobSourceAccessResponse>
{
    public async Task<ChangeJobSourceAccessResponse> Handle(ChangeJobSourceAccessCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        // Sans nouvel essai : l'écran a lu un état qui n'est plus.
        if (source.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        var isChanged = source.ChangeAccess(
            command.ListUrl, command.Mode, command.Platform, command.LinkFilter, command.RequestBody, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isChanged)
        {
            await sources.Save(source, cancellationToken);
        }

        return new ChangeJobSourceAccessResponse(source.Id, isChanged);
    }
}