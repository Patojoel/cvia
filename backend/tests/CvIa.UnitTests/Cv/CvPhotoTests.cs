using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-040 et UC-046 : la photo, sa retouche et le choix entre les deux.</summary>
public sealed class CvPhotoTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    public static byte[] Jpeg(byte marker = 1) => [0xFF, 0xD8, 0xFF, 0xE0, marker];

    public static byte[] Png() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0];

    [Fact]
    public void A_photo_is_a_jpeg_png_or_webp_of_2_mb_at_most()
    {
        Assert.Equal(CvFiles.Jpeg, CvPhoto.Upload(UserId, Jpeg(), Now).Original.ContentType);
        Assert.Equal(CvFiles.Png, CvPhoto.Upload(UserId, Png(), Now).Original.ContentType);
        Assert.Throws<PhotoNotSupported>(() => CvPhoto.Upload(UserId, [0x25, 0x50, 0x44, 0x46], Now));
        Assert.Throws<PhotoNotSupported>(() => CvPhoto.Upload(UserId, [], Now));
        var tooBig = new byte[CvFiles.MaxPhotoBytes + 1];
        Jpeg().CopyTo(tooBig, 0);
        Assert.Throws<PhotoNotSupported>(() => CvPhoto.Upload(UserId, tooBig, Now));
    }

    [Fact]
    public void A_retouch_is_kept_beside_the_original_and_used_only_once_chosen()
    {
        var photo = CvPhoto.Restore(UserId, CvImage.Of(Jpeg(1)), Now, null, false, version: 3);

        photo.ReceiveRetouch(3, Jpeg(2), Now);

        Assert.Equal(Jpeg(1), photo.Current.Content);
        photo.Use(retouched: true);
        Assert.Equal(Jpeg(2), photo.Current.Content);
        photo.Use(retouched: false);
        Assert.Equal(Jpeg(1), photo.Current.Content);
    }

    [Fact]
    public void A_retouch_of_a_photo_replaced_meanwhile_is_refused()
    {
        var photo = CvPhoto.Restore(UserId, CvImage.Of(Jpeg()), Now, null, false, version: 4);

        Assert.Throws<CvPhotoChanged>(() => photo.ReceiveRetouch(3, Jpeg(2), Now));
    }

    [Fact]
    public void A_new_photo_erases_the_retouch()
    {
        var photo = CvPhoto.Restore(UserId, CvImage.Of(Jpeg(1)), Now, new CvRetouch(CvImage.Of(Jpeg(2)), Now), usesRetouched: true, version: 2);

        photo.Replace(Jpeg(3), Now.AddDays(1));

        Assert.Null(photo.Retouched);
        Assert.False(photo.UsesRetouched);
        Assert.Equal(Jpeg(3), photo.Current.Content);
    }

    [Fact]
    public void Using_a_retouch_that_does_not_exist_is_refused()
    {
        var photo = CvPhoto.Upload(UserId, Jpeg(), Now);

        Assert.Throws<CvPhotoRetouchMissing>(() => photo.Use(retouched: true));
    }
}