using System.Data.Common;

using CvIa.Application.Ai;
using CvIa.Application.JobCatalog;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog.Errors;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>La garde par page, la même à l'essai et la nuit.</summary>
public sealed class PostingAnalyzerTrapTests
{
    private sealed class BrokenDatabase() : DbException("panne");

    public static TheoryData<Exception> Traps =>
        [new FormatException(), new OverflowException(), new InvalidOperationException(), new OperationCanceledException()];

    [Theory]
    [MemberData(nameof(Traps))]
    public void Any_failure_while_reading_a_page_makes_it_unreadable(Exception error) =>
        Assert.True(PostingAnalyzer.IsTrap(error, TestContext.Current.CancellationToken));

    [Fact]
    public void A_database_failure_a_business_error_and_a_requested_stop_are_not_trapped_pages()
    {
        Assert.False(PostingAnalyzer.IsTrap(new BrokenDatabase(), CancellationToken.None));
        Assert.False(PostingAnalyzer.IsTrap(new InvalidOperationException("x", new BrokenDatabase()), CancellationToken.None));
        Assert.False(PostingAnalyzer.IsTrap(new JobSiteReadingOff(), CancellationToken.None));
        Assert.False(PostingAnalyzer.IsTrap(new OperationCanceledException(), new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task UC120_R8_a_page_said_to_ask_for_money_is_refused_without_the_assistant()
    {
        var analyzer = new PostingAnalyzer(new AiCallContext(), new FakeTimeProvider());
        var page = new PostingPage("Comptable à Douala", Structured: null, AsksMoney: true);

        var analysis = await analyzer.Analyze(
            "https://a.test/1", page, "CM", Guid.Empty, (_, _) => throw new InvalidOperationException(), CancellationToken.None);

        Assert.Equal("money", analysis.Reason);
    }
}