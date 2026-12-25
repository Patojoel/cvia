using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.DataExport.Queries.ExportMyData;

public sealed class ExportMyDataHandler(IMeReader accounts, IMyDataArchive archive) : IQueryHandler<ExportMyDataQuery, MyDataFile>
{
    public async Task<MyDataFile> Handle(ExportMyDataQuery query, CancellationToken cancellationToken)
    {
        var me = await accounts.Find(query.UserId, cancellationToken) ?? throw new UserNotFound();
        return await archive.Of(query.UserId, me.UiLanguage, cancellationToken);
    }
}