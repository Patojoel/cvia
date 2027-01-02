using CvIa.Application.Shared;

namespace CvIa.UnitTests.Shared;

public sealed class PageRequestTests
{
    [Fact]
    public void Without_a_wish_the_first_ten_rows_are_read()
    {
        var page = PageRequest.Of(null, null);

        Assert.Equal(new PageRequest(1, 10), page);
        Assert.Equal(0, page.Skip);
    }

    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(50, 50)]
    [InlineData(int.MaxValue, 50)]
    public void A_page_never_holds_zero_rows_nor_the_whole_table(int asked, int read) =>
        Assert.Equal(read, PageRequest.Of(1, asked).Size);

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(3, 3, 20)]
    [InlineData(4, 3, 20)]
    [InlineData(int.MaxValue, 3, 20)]
    [InlineData(0, 1, 0)]
    public void A_page_that_does_not_exist_becomes_the_nearest_one(int asked, int read, int skipped)
    {
        var page = new PageRequest(asked, 10).Within(23);

        Assert.Equal(read, page.Number);
        Assert.Equal(skipped, page.Skip);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(int.MaxValue, 5)]
    public void The_last_page_follows_the_total(int total, int last) =>
        Assert.Equal(last, new PageRequest(5, 10).Within(total).Number);
}