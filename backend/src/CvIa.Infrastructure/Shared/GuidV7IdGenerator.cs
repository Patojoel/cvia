using CvIa.Application.Shared;

namespace CvIa.Infrastructure.Shared;

internal sealed class GuidV7IdGenerator(TimeProvider clock) : IIdGenerator
{
    public Guid NewId() => Guid.CreateVersion7(clock.GetUtcNow());
}