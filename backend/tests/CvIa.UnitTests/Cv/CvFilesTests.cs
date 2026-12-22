using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-034 R8 et UC-033 : le type d'un fichier se lit sur son contenu, jamais sur son nom.</summary>
public sealed class CvFilesTests
{
    [Theory]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }, CvFiles.Pdf)]
    [InlineData(new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14 }, CvFiles.Docx)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, CvFiles.Jpeg)]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 }, CvFiles.Png)]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, CvFiles.Webp)]
    public void A_pdf_a_word_file_or_a_photo_is_accepted(byte[] content, string expected) =>
        Assert.Equal(expected, CvFiles.DocumentType(content));

    [Fact]
    public void An_executable_renamed_as_pdf_is_refused() =>
        Assert.Throws<CvFileNotSupported>(() => CvFiles.DocumentType("MZ\u0090\u0000"u8.ToArray()));

    [Fact]
    public void An_empty_or_too_large_file_is_refused()
    {
        Assert.Throws<CvFileNotSupported>(() => CvFiles.DocumentType([]));
        var tooLarge = new byte[CvFiles.MaxDocumentBytes + 1];
        "%PDF"u8.CopyTo(tooLarge);
        Assert.Throws<CvFileNotSupported>(() => CvFiles.DocumentType(tooLarge));
    }

    [Theory]
    [InlineData(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }, "audio/webm")]
    [InlineData(new byte[] { 0x4F, 0x67, 0x67, 0x53 }, "audio/ogg")]
    [InlineData(new byte[] { 0, 0, 0, 0x20, 0x66, 0x74, 0x79, 0x70 }, "audio/mp4")]
    public void A_voice_recording_from_a_phone_is_accepted(byte[] content, string expected) =>
        Assert.Equal(expected, CvFiles.AudioType(content));

    [Fact]
    public void A_pdf_sent_as_a_voice_recording_is_refused() =>
        Assert.Throws<AudioNotSupported>(() => CvFiles.AudioType("%PDF-1.7"u8.ToArray()));
}