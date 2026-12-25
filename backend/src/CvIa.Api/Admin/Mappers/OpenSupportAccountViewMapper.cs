using CvIa.Application.Admin.Commands.OpenSupportAccountView;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin.Mappers;

internal static class OpenSupportAccountViewMapper
{
    public static OpenSupportAccountViewCommand ToCommand(Guid userId, ICurrentUser admin) => new(admin.UserId, userId);
}