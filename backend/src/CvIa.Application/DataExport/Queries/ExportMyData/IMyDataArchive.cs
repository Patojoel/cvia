namespace CvIa.Application.DataExport.Queries.ExportMyData;

public interface IMyDataArchive
{
    Task<MyDataFile> Of(Guid userId, string language, CancellationToken cancellationToken);
}