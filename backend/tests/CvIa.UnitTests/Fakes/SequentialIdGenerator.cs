using CvIa.Application.Shared;

namespace CvIa.UnitTests.Fakes;

internal sealed class SequentialIdGenerator : IIdGenerator
{
    private int _next;

    public Guid NewId() => new($"0193d5a0-0000-7000-8000-{++_next:D12}");
}