using CvIa.Application.Shared;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Commands.SaveCvStyle;

/// <summary>Un réglage inconnu (422 <c>CV_STYLE_INVALID</c>) ou une couleur illisible sur le fond (422 <c>CV_COLOR_UNREADABLE</c>) est refusé.</summary>
public sealed class SaveCvStyleHandler(ICvStyleRepository styles, TimeProvider clock) : ICommandHandler<SaveCvStyleCommand, SaveCvStyleResponse>
{
    public async Task<SaveCvStyleResponse> Handle(SaveCvStyleCommand command, CancellationToken cancellationToken)
    {
        var settings = new CvStyleSettings(
            command.Font, command.TextSize, command.Spacing, command.PhotoShape, command.Accent, command.TextColor, command.Background);
        var style = await styles.Find(command.UserId, cancellationToken);
        if (style is null)
        {
            style = CvStyle.Choose(command.UserId, settings, clock.GetUtcNow());
        }
        else
        {
            style.Change(settings, clock.GetUtcNow());
        }

        await styles.Save(style, cancellationToken);
        var saved = style.Settings;
        return new SaveCvStyleResponse(saved.Font, saved.TextSize, saved.Spacing, saved.PhotoShape, saved.Accent, saved.TextColor, saved.Background);
    }
}