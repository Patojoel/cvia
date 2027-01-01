using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.Fakes;

public sealed class FixedSourceListFile : ISourceListFile
{
    public List<SourceListRow> Rows { get; } = [];

    public IReadOnlyList<SourceListRow> Read(byte[] content) => Rows;
}