using CvIa.Domain.Documents;
using CvIa.Domain.Documents.Errors;

namespace CvIa.UnitTests.Documents;

/// <summary>UC-048 : l'apparence du CV (R1 à R3, R6).</summary>
public sealed class CvStyleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Colors_are_written_in_upper_case_and_a_null_color_is_the_template_one()
    {
        var style = CvStyle.Choose(
            Guid.NewGuid(), CvStyleSettings.Default with { Accent = "#1e3a8a", Background = "#fffbeb" }, Now);

        Assert.Equal("#1E3A8A", style.Settings.Accent);
        Assert.Equal("#FFFBEB", style.Settings.Background);
        Assert.Null(style.Settings.TextColor);
    }

    [Theory]
    [InlineData("1E3A8A")]
    [InlineData("#1E3A8")]
    [InlineData("#GGGGGG")]
    [InlineData("red")]
    public void A_badly_written_color_is_refused(string color) =>
        Assert.Throws<CvStyleInvalid>(() => CvStyle.Check(CvStyleSettings.Default with { Accent = color }));

    [Fact]
    public void An_unknown_font_size_spacing_or_shape_is_refused()
    {
        Assert.Throws<CvStyleInvalid>(() => CvStyle.Check(CvStyleSettings.Default with { Font = "comic-sans" }));
        Assert.Throws<CvStyleInvalid>(() => CvStyle.Check(CvStyleSettings.Default with { TextSize = "huge" }));
        Assert.Throws<CvStyleInvalid>(() => CvStyle.Check(CvStyleSettings.Default with { Spacing = "wide" }));
        Assert.Throws<CvStyleInvalid>(() => CvStyle.Check(CvStyleSettings.Default with { PhotoShape = "star" }));
    }

    [Fact]
    public void R3_light_yellow_text_on_white_is_refused()
    {
        Assert.Throws<CvColorUnreadable>(() => CvStyle.Check(CvStyleSettings.Default with { TextColor = "#FDE047" }));
    }

    [Fact]
    public void R3_dark_text_on_a_dark_background_is_refused_even_with_the_default_text()
    {
        Assert.Throws<CvColorUnreadable>(() => CvStyle.Check(CvStyleSettings.Default with { Background = "#1F2937" }));
    }

    [Fact]
    public void R3_an_accent_needs_3_to_1_on_the_background_but_light_text_on_a_dark_page_passes()
    {
        Assert.Throws<CvColorUnreadable>(() => CvStyle.Check(CvStyleSettings.Default with { Accent = "#93C5FD" }));

        var dark = CvStyle.Check(CvStyleSettings.Default with { TextColor = "#F9FAFB", Background = "#111827", Accent = "#FBBF24" });

        Assert.Equal("#FBBF24", dark.Accent);
    }

    [Fact]
    public void Contrast_follows_wcag_from_1_to_21()
    {
        Assert.Equal(21, CvColors.Contrast("#000000", "#FFFFFF"), precision: 1);
        Assert.Equal(1, CvColors.Contrast("#777777", "#777777"), precision: 2);
        Assert.Equal(4.48, CvColors.Contrast("#777777", "#FFFFFF"), precision: 2);
    }

    [Fact]
    public void R6_changing_back_to_the_template_settings_clears_every_choice()
    {
        var style = CvStyle.Choose(
            Guid.NewGuid(), new CvStyleSettings(CvFonts.Merriweather, CvTextSizes.Large, CvSpacings.Airy, CvPhotoShapes.Round, "#1E3A8A", null, null), Now);

        style.Change(CvStyleSettings.Default, Now.AddMinutes(1));

        Assert.Equal(CvStyleSettings.Default, style.Settings);
        Assert.Equal(Now.AddMinutes(1), style.UpdatedAt);
    }
}