using CvIa.Application.Shared;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Commands.ForgetCvLayout;

/// <summary>UC-037 : le CV global supprimé, la mise en page et l'apparence (UC-048) mémorisées s'oublient aussi.</summary>
public sealed class ForgetCvLayoutHandler(ICvLayoutRepository layouts, ICvStyleRepository styles)
    : ICommandHandler<ForgetCvLayoutCommand, ForgetCvLayoutResponse>
{
    public async Task<ForgetCvLayoutResponse> Handle(ForgetCvLayoutCommand command, CancellationToken cancellationToken)
    {
        var style = await styles.Find(command.UserId, cancellationToken);
        if (style is not null)
        {
            await styles.Delete(style, cancellationToken);
        }

        var layout = await layouts.Find(command.UserId, cancellationToken);
        if (layout is null)
        {
            return new ForgetCvLayoutResponse(IsForgotten: style is not null);
        }

        await layouts.Delete(layout, cancellationToken);
        return new ForgetCvLayoutResponse(IsForgotten: true);
    }
}