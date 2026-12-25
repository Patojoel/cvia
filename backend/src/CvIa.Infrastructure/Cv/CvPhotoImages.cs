using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Infrastructure.Shared.Images;

using QuestPDF.Infrastructure;

namespace CvIa.Infrastructure.Cv;

/// <summary>UC-040 : du JPEG, que lisent aussi bien le PDF que Word.</summary>
internal sealed class CvPhotoImages(ImageRedrawer images) : ICvPhotoImages
{
    private const int MaxSide = 1_200;

    public async Task<byte[]> ToJpeg(byte[] content, CancellationToken cancellationToken)
    {
        _ = CvFiles.PhotoType(content);
        return await images.Redraw(content, MaxSide, ImageFormat.Jpeg, cancellationToken) ?? throw new PhotoNotSupported();
    }
}