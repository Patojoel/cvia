namespace CvIa.Application.Billing.Queries.ListMyCreditEntries;

public interface IListMyCreditEntriesReader
{
    Task<MyCreditEntriesReadModel> Read(ListMyCreditEntriesQuery query, CancellationToken cancellationToken);
}