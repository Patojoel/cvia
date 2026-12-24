using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-037 : supprimer son CV global ; UC-038 : le créer à la main.</summary>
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

    [Fact]
    public void UC038_R4_a_hand_written_cv_keeps_exactly_the_answers_of_the_candidate()
    {
        var id = Guid.CreateVersion7();

        var cv = GlobalCv.CreateByHand(id, UserId, ACvDocument.Complete(), Now);

        Assert.True(cv.IsNew);
        Assert.Equal(id, cv.Id);
        Assert.Equal(UserId, cv.UserId);
        Assert.Equal(ACvDocument.Complete().Summary, cv.Document.Summary);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UC038_R5_a_cv_without_a_name_is_refused(string name)
    {
        var document = ACvDocument.Complete() with { Identity = CvIdentity.Empty with { FullName = name } };

        Assert.Throws<CvDraftIncomplete>(() => GlobalCv.CreateByHand(Guid.CreateVersion7(), UserId, document, Now));
    }

    [Fact]
    public void UC038_R12_only_the_identity_remains_for_the_next_cv()
    {
        var identity = ACvDocument.Complete().Identity;
        var kept = CvDraft.OfIdentity(UserId, identity, Now);

        Assert.Equal(identity with { BirthDate = "", Nationality = "", MaritalStatus = "" }, kept.Document.Identity);
        Assert.Empty(kept.Document.Experiences);
        Assert.Empty(kept.Document.Skills);
        Assert.Equal("", kept.Document.Summary);
        Assert.Equal(CvDraft.AfterIdentity, kept.Step);
    }

    [Fact]
    public void UC038_R12_birth_date_nationality_and_marital_status_are_forgotten()
    {
        var personal = ACvDocument.Complete().Identity with { BirthDate = "1996-02-03", Nationality = "Camerounaise", MaritalStatus = "Célibataire" };
        var existing = CvDraft.Start(UserId, ACvDocument.Complete() with { Identity = personal }, "skills.list", Now);

        existing.KeepOnly(personal, Now);

        foreach (var kept in new[] { existing, CvDraft.OfIdentity(UserId, personal, Now) })
        {
            Assert.Equal(personal.FullName, kept.Document.Identity.FullName);
            Assert.Equal(personal.Phone, kept.Document.Identity.Phone);
            Assert.Equal("", kept.Document.Identity.BirthDate);
            Assert.Equal("", kept.Document.Identity.Nationality);
            Assert.Equal("", kept.Document.Identity.MaritalStatus);
        }
    }

    [Fact]
    public void A_text_that_the_database_cannot_store_is_refused()
    {
        var document = ACvDocument.Complete() with { Summary = "Bon\0jour" };

        Assert.Throws<CvDocumentInvalid>(() => GlobalCv.CreateByHand(Guid.CreateVersion7(), UserId, document, Now));
    }
}