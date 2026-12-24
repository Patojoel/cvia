using CvIa.Application.Identity.Commands.GrantAdminRole;
using CvIa.Application.Identity.Commands.RevokeAdminRole;
using CvIa.Application.Shared;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Api.Shared.Operator;

/// <summary>
/// UC-070, UC-071 : les commandes de l'exploitant, lancées sur le serveur par l'exécutable de l'API, sans route ni écran.
/// La sortie est un code, jamais le numéro ni l'identifiant saisis.
/// Préférer <c>--user</c> (le <c>id</c> de <c>GET /api/v1/me</c>) : un numéro tapé resterait dans l'historique du shell.
/// </summary>
internal static class OperatorCommands
{
    private const string Usage = "Usage : admin grant-role|revoke-role --user <uuid> | --phone <numéro au format +237...>";

    public static bool Matches(string[] args) => args is ["admin", ..];

    /// <returns>0 si le compte est dans l'état demandé, 1 si la demande est refusée ou incomprise.</returns>
    public static async Task<int> Run(IServiceProvider services, string[] args, TextWriter output, CancellationToken cancellationToken)
    {
        if (args is not ["admin", "grant-role" or "revoke-role", "--phone" or "--user", var value])
        {
            return await Answer(output, Usage, exitCode: 1);
        }

        var byPhone = args[2] == "--phone";
        Guid? userId = null;
        if (!byPhone)
        {
            if (!Guid.TryParse(value, out var id))
            {
                return await Answer(output, Usage, exitCode: 1);
            }

            userId = id;
        }

        var phoneNumber = byPhone ? value : null;
        await using var scope = services.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        try
        {
            var outcome = args[1] == "grant-role"
                ? (await commands.Send(new GrantAdminRoleCommand(userId, phoneNumber), cancellationToken)).IsGranted ? "granted" : "already_admin"
                : (await commands.Send(new RevokeAdminRoleCommand(userId, phoneNumber), cancellationToken)).IsRevoked ? "revoked" : "not_admin";
            return await Answer(output, outcome, exitCode: 0);
        }
        catch (DomainError error)
        {
            return await Answer(output, error.Code, exitCode: 1);
        }
    }

    private static async Task<int> Answer(TextWriter output, string text, int exitCode)
    {
        await output.WriteLineAsync(text);
        return exitCode;
    }
}