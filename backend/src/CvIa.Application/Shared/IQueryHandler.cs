namespace CvIa.Application.Shared;

public interface IQueryHandler<in TQuery, TReadModel>
    where TQuery : IQuery<TReadModel>
{
    Task<TReadModel> Handle(TQuery query, CancellationToken cancellationToken);
}