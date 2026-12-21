using CvIa.Application.Shared;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Queries.GetMe;

public sealed class GetMeHandler(IMeReader reader) : IQueryHandler<GetMeQuery, MeReadModel>
{
    public async Task<MeReadModel> Handle(GetMeQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) ?? throw new UserNotFound();
}