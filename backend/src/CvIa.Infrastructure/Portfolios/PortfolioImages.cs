using CvIa.Application.Portfolios.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios.Errors;
using CvIa.Infrastructure.Shared.Images;

using QuestPDF.Infrastructure;

namespace CvIa.Infrastructure.Portfolios;

/// <summary>UC-101 R5.</summary>
internal sealed class PortfolioImages(ImageRedrawer images) : IPortfolioImages
{
    private const int MaxSide = 1_600;

    public async Task<byte[]> ToWebP(byte[] content, CancellationToken cancellationToken) => content.Length is 0 or > CvFiles.MaxPhotoBytes
        ? throw new PortfolioImageInvalid()
        : await images.Redraw(content, MaxSide, ImageFormat.Webp, cancellationToken) ?? throw new PortfolioImageInvalid();
}