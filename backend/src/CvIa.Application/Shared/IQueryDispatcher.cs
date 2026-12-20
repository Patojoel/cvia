namespace CvIa.Application.Shared;

public interface IQueryDispatcher
{
    Task<TReadModel> Send<TReadModel>(IQuery<TReadModel> query, CancellationToken cancellationToken);
}