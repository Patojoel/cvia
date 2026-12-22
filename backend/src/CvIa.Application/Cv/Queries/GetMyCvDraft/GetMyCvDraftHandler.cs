using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyCvDraft;

/// <summary>Jamais 404 : un parcours pas commencé est un brouillon vide.</summary>
public sealed class GetMyCvDraftHandler(IMyCvDraftReader reader) : IQueryHandler<GetMyCvDraftQuery, CvDraftReadModel>
{
    public async Task<CvDraftReadModel> Handle(GetMyCvDraftQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) ?? new CvDraftReadModel(CvDocument.Empty, "", UpdatedAt: null);
}