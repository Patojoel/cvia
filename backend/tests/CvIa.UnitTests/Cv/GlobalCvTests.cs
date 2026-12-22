using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-037 : supprimer son CV global.</summary>
public sealed class GlobalCvTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Deleting_the_global_cv_announces_it_so_its_layout_is_forgotten()
    {
        var cv = GlobalCv.Restore(Guid.CreateVersion7(), UserId, ACvDocument.Complete(), Now, version: 3);

        cv.Delete(Now.AddHours(1));

        var deleted = Assert.IsType<GlobalCvDeleted>(Assert.Single(cv.PullEvents()));
        Assert.Equal(cv.Id, deleted.GlobalCvId);
        Assert.Equal(UserId, deleted.UserId);
        Assert.Equal(Now.AddHours(1), deleted.OccurredAt);
        Assert.Equal("cv.global_cv_deleted", deleted.Type);
    }
}