using CvIa.Application.Portfolios.Commands.AddPortfolioImage;
using CvIa.Application.Portfolios.Ports;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-101 R5 : refaire une image coûte cher au serveur ; elle n'est refaite que si elle a sa place.</summary>
public sealed class AddPortfolioImageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private readonly Portfolio _portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);
    private readonly CountingImages _images = new();
    private readonly PortfolioProject _project = PortfolioProject.Of(Guid.CreateVersion7(), "Site", "", "", []);

    public AddPortfolioImageTests() => _portfolio.SaveProject(_project, Now);

    [Fact]
    public async Task A_new_image_is_made_again_once()
    {
        var imageId = Guid.CreateVersion7();

        await Add(_project.Id, imageId);
        await Add(_project.Id, imageId);

        Assert.Equal(1, _images.Count);
        Assert.Equal(imageId, Assert.Single(_portfolio.Projects[0].Images).Id);
    }

    [Fact]
    public async Task An_unknown_project_is_refused_before_the_image_is_read()
    {
        await Assert.ThrowsAsync<PortfolioProjectNotFound>(() => Add(Guid.CreateVersion7(), Guid.CreateVersion7()));

        Assert.Equal(0, _images.Count);
    }

    [Fact]
    public async Task A_full_project_is_refused_before_the_image_is_read()
    {
        for (var i = 0; i < PortfolioRules.MaxImages; i++)
        {
            _portfolio.AddImage(_project.Id, Guid.CreateVersion7(), [1], Now);
        }

        await Assert.ThrowsAsync<PortfolioImageLimit>(() => Add(_project.Id, Guid.CreateVersion7()));

        Assert.Equal(0, _images.Count);
    }

    private Task<AddPortfolioImageResponse> Add(Guid projectId, Guid imageId) =>
        new AddPortfolioImageHandler(new OnePortfolio(_portfolio), _images, new FakeTimeProvider(Now))
            .Handle(new AddPortfolioImageCommand(_portfolio.UserId, projectId, imageId, [1, 2, 3]), TestContext.Current.CancellationToken);

    private sealed class CountingImages : IPortfolioImages
    {
        public int Count { get; private set; }

        public Task<byte[]> ToWebP(byte[] content, CancellationToken cancellationToken)
        {
            Count++;
            return Task.FromResult(content);
        }
    }

    private sealed class OnePortfolio(Portfolio portfolio) : IPortfolioRepository
    {
        public Task<Portfolio?> Find(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<Portfolio?>(userId == portfolio.UserId ? portfolio : null);

        public Task Save(Portfolio saved, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task Delete(Portfolio deleted, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}