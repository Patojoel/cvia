using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyCvImport;

/// <summary>Absent, pas encore lu ou d'un autre compte : 404.</summary>
public sealed class GetMyCvImportHandler(IMyCvImportReader reader) : IQueryHandler<GetMyCvImportQuery, CvImportReadModel>
{
    public async Task<CvImportReadModel> Handle(GetMyCvImportQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, query.ImportId, cancellationToken) ?? throw new CvImportNotFound();
}