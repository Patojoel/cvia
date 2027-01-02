using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.ListMyCreditEntries;

public sealed class ListMyCreditEntriesHandler(IListMyCreditEntriesReader reader) : IQueryHandler<ListMyCreditEntriesQuery, MyCreditEntriesReadModel>
{
    public Task<MyCreditEntriesReadModel> Handle(ListMyCreditEntriesQuery query, CancellationToken cancellationToken) =>
        reader.Read(query, cancellationToken);
}