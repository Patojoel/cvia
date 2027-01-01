using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R15 : une page qui recopie une annonce ne détourne jamais son contact.</summary>
public sealed class PostingContactTests
{
    private static readonly PostingContact Real = new("recruteur@sawa.test", "+237699001122");
    private static readonly PostingContact Fake = new("faux@copie.test", null);

    [Fact]
    public void UC120_R15_a_copy_never_gives_its_contact()
    {
        Assert.Null(PostingContact.AfterCopy(kept: null, Fake));
        Assert.Equal(Real, PostingContact.AfterCopy(Real, copy: null));
        Assert.Equal(Real, PostingContact.AfterCopy(Real, Real));
    }

    [Fact]
    public void UC120_R15_only_what_both_pages_write_stays()
    {
        Assert.Equal(new PostingContact("recruteur@sawa.test", null), PostingContact.AfterCopy(Real, new PostingContact("Recruteur@SAWA.test", null)));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterCopy(new PostingContact(null, "+237699001122"), Fake));
        Assert.Equal(
            new PostingContact(null, "+237699001122"),
            PostingContact.AfterChange(new PostingContact(null, "+237699001122"), new PostingContact("faux@copie.test", "+237699001122"), isCopied: true));
    }

    [Fact]
    public void UC120_R15_two_pages_that_disagree_leave_no_contact_forever()
    {
        Assert.Equal(PostingContact.Contested, PostingContact.AfterCopy(Real, Fake));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterCopy(Real, new PostingContact(null, "+237611111111")));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterCopy(PostingContact.Contested, Real));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterChange(PostingContact.Contested, Real, isCopied: false));
    }

    [Fact]
    public void UC120_R15_the_first_page_changes_its_contact_only_while_no_other_page_carries_the_posting()
    {
        Assert.Equal(Fake, PostingContact.AfterChange(Real, Fake, isCopied: false));
        Assert.Null(PostingContact.AfterChange(Real, read: null, isCopied: false));
        Assert.Equal(Real, PostingContact.AfterChange(Real, Real, isCopied: true));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterChange(Real, Fake, isCopied: true));
        Assert.Equal(PostingContact.Contested, PostingContact.AfterChange(kept: null, Fake, isCopied: true));
        Assert.Null(PostingContact.AfterChange(Real, read: null, isCopied: true));
    }
}