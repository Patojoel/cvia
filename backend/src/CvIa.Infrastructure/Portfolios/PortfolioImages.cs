using CvIa.Application.Portfolios.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;
using CvIa.Infrastructure.Shared.Images;

using QuestPDF.Infrastructure;

namespace CvIa.Infrastructure.Portfolios;

/// <summary>UC-101 R5.</summary>
internal sealed class PortfolioImages(ImageRedrawer images) : IPortfolioImages
{
    private const int MaxSide = 1_600;

    public async Task<PortfolioPicture> ToWebP(byte[] content, CancellationToken cancellationToken)
    {
        var webp = content.Length is 0 or > CvFiles.MaxPhotoBytes
            ? null
            : await images.Redraw(content, MaxSide, ImageFormat.Webp, cancellationToken);
        // La taille de l'image refaite, pas celle qu'annonçait le fichier reçu.
        return webp is not null && ImageDimensions.Read(webp) is { } size
            ? new PortfolioPicture(webp, size.Width, size.Height)
            : throw new PortfolioImageInvalid();
    }
}