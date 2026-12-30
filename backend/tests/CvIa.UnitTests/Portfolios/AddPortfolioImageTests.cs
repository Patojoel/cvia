using CvIa.Application.Portfolios.Commands.AddPortfolioImage;
using CvIa.Application.Portfolios.Commands.SavePortfolioImage;
using CvIa.Application.Portfolios.Ports;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;
using CvIa.UnitTests.Fakes;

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
        var image = Assert.Single(_portfolio.Projects[0].Images);
        Assert.Equal((imageId, 400, 300), (image.Id, image.New!.Width, image.New.Height));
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
            _portfolio.AddImage(_project.Id, Guid.CreateVersion7(), new PortfolioPicture([1], 400, 300), Now);
        }

        await Assert.ThrowsAsync<PortfolioImageLimit>(() => Add(_project.Id, Guid.CreateVersion7()));

        Assert.Equal(0, _images.Count);
    }

    [Fact]
    public async Task A_project_filled_while_the_image_was_made_again_keeps_its_five_images()
    {
        _images.Meanwhile = () =>
        {
            for (var i = 0; i < PortfolioRules.MaxImages; i++)
            {
                _portfolio.AddImage(_project.Id, Guid.CreateVersion7(), new PortfolioPicture([1], 400, 300), Now);
            }
        };

        await Assert.ThrowsAsync<PortfolioImageLimit>(() => Add(_project.Id, Guid.CreateVersion7()));

        Assert.Equal(PortfolioRules.MaxImages, _portfolio.Projects[0].Images.Count);
    }

    private Task<AddPortfolioImageResponse> Add(Guid projectId, Guid imageId)
    {
        var portfolios = new OnePortfolio(_portfolio);
        var commands = new HandlersCommandDispatcher().Register(new SavePortfolioImageHandler(portfolios, new FakeTimeProvider(Now)));
        return new AddPortfolioImageHandler(portfolios, _images, commands)
            .Handle(new AddPortfolioImageCommand(_portfolio.UserId, projectId, imageId, [1, 2, 3]), TestContext.Current.CancellationToken);
    }

    private sealed class CountingImages : IPortfolioImages
    {
        public int Count { get; private set; }

        public Action? Meanwhile { get; set; }

        public Task<PortfolioPicture> ToWebP(byte[] content, CancellationToken cancellationToken)
        {
            Count++;
            Meanwhile?.Invoke();
            return Task.FromResult(new PortfolioPicture(content, 400, 300));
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