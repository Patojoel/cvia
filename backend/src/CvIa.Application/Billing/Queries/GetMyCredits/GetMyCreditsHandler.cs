using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyCredits;

public sealed class GetMyCreditsHandler(IMyCreditsReader reader) : IQueryHandler<GetMyCreditsQuery, MyCreditsReadModel>
{
    /// <summary>Pas de pagination tant qu'un compte n'a que quelques mouvements : elle viendra avec les débits (UC-025).</summary>
    public const int MaxEntries = 50;

    public Task<MyCreditsReadModel> Handle(GetMyCreditsQuery query, CancellationToken cancellationToken) =>
        reader.Read(query.UserId, MaxEntries, cancellationToken);
}