using System.Globalization;

using CvIa.Application.Identity.Commands.GrantAdminRole;
using CvIa.Application.Identity.Commands.RevokeAdminRole;
using CvIa.Application.JobAlerts.Commands.SaveJobAlert;
using CvIa.Application.JobCatalog.Commands.SeedDemoFollowUp;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceChecks;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSources;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceTrials;
using CvIa.Application.JobCatalog.Commands.SeedDemoNight;
using CvIa.Application.JobCatalog.Commands.SeedTrades;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Commands.BackfillObtained;
using CvIa.Application.JobSearches.Commands.SeedDemoObtained;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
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

    private const string CatalogUsage = "Usage : catalog seed-trades|seed-demo|backfill-obtained|night --now";

    private static readonly Guid DemoAlertId = Guid.Parse("01941f29-7c00-7000-8000-000000000301");

    public static bool Matches(string[] args) => args is ["admin" or "catalog", ..];

    /// <returns>0 si le compte est dans l'état demandé, 1 si la demande est refusée ou incomprise.</returns>
    public static async Task<int> Run(IServiceProvider services, string[] args, TextWriter output, CancellationToken cancellationToken)
    {
        if (args is ["catalog", ..])
        {
            return await RunCatalog(services, args, output, cancellationToken);
        }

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

    // « catalog seed-trades » : la liste des métiers, aussi en production. « catalog seed-demo » : elle, puis des sources inventées, leurs
    // annonces et une nuit de lecture, jamais en production.
    private static async Task<int> RunCatalog(
        IServiceProvider services, string[] args, TextWriter output, CancellationToken cancellationToken)
    {
        // UC-120 : le passage de nuit à la main, pour l'essayer ; jamais sur un serveur déployé.
        if (args is ["catalog", "night", "--now"])
        {
            var host = services.GetRequiredService<IHostEnvironment>();
            return !host.IsDevelopment() && !host.IsEnvironment("Test")
                ? await Answer(output, "not_here", exitCode: 1)
                : await Night(services.GetRequiredService<INightPass>(), output, cancellationToken);
        }

        // UC-121 R12 : les offres données avant que la base sache qui les a. Relançable sans doubler.
        if (args is ["catalog", "backfill-obtained"])
        {
            return await Backfill(services, output, cancellationToken);
        }

        if (args is not ["catalog", "seed-trades" or "seed-demo"])
        {
            return await Answer(output, CatalogUsage, exitCode: 1);
        }

        var isDemo = args[1] == "seed-demo";
        if (isDemo && services.GetRequiredService<IHostEnvironment>().IsProduction())
        {
            return await Answer(output, "not_in_production", exitCode: 1);
        }

        await using var scope = services.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        var trades = await commands.Send(new SeedTradesCommand(), cancellationToken);
        if (!isDemo)
        {
            var culture = CultureInfo.InvariantCulture;
            return await Answer(output, $"trades {trades.Trades.ToString(culture)} names {trades.Names.ToString(culture)}", exitCode: 0);
        }

        var seeded = await commands.Send(new SeedDemoJobSourcesCommand(), cancellationToken);
        await commands.Send(new SeedDemoJobSourceChecksCommand(), cancellationToken);
        // Les essais sont des tâches d'un administrateur : sans lui, ils attendent le prochain passage.
        await commands.Send(new SeedDemoJobSourceTrialsCommand(), cancellationToken);
        await commands.Send(new SeedDemoNightCommand(), cancellationToken);
        // Après la nuit, une fois ses annonces écrites : le Cameroun devient prêt, donc l'achat qui suit est un vrai.
        await commands.Send(new SeedDemoFollowUpCommand(), cancellationToken);
        // Le seul compte que cette commande connaît : le premier administrateur.
        if (await scope.ServiceProvider.GetRequiredService<IDemoAdmin>().Find(cancellationToken) is { } admin)
        {
            await commands.Send(new SeedDemoObtainedCommand(admin), cancellationToken);
            await SeedDemoAlert(commands, admin, cancellationToken);
        }

        return await Answer(output, $"seeded {seeded.Added.ToString(CultureInfo.InvariantCulture)}", exitCode: 0);
    }

    // UC-121 A1 : une alerte de démo, au même id : relancée, elle n'en crée pas d'autre.
    private static async Task SeedDemoAlert(ICommandDispatcher commands, Guid admin, CancellationToken cancellationToken)
    {
        try
        {
            await commands.Send(
                new SaveJobAlertCommand(admin, DemoAlertId, "comptable", "", "", OfferFitLevels.Close), cancellationToken);
        }
        catch (DomainError)
        {
            // Sans CV global, ou avec déjà trois alertes : le compte reste comme il est.
        }
    }

    private static async Task<int> Backfill(IServiceProvider services, TextWriter output, CancellationToken cancellationToken)
    {
        var (added, skipped) = (0, 0);
        foreach (var fromAlerts in new[] { false, true })
        {
            Guid? after = Guid.Empty;
            while (after is { } from)
            {
                // Une portée par lot : le contexte ne grossit pas.
                await using var scope = services.CreateAsyncScope();
                var lot = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new BackfillObtainedCommand(fromAlerts, from), cancellationToken);
                (added, skipped, after) = (added + lot.Added, skipped + lot.Skipped, lot.Next);
            }
        }

        var culture = CultureInfo.InvariantCulture;
        return await Answer(output, $"obtained {added.ToString(culture)} skipped {skipped.ToString(culture)}", exitCode: 0);
    }

    private static async Task<int> Night(INightPass night, TextWriter output, CancellationToken cancellationToken)
    {
        var status = await night.RunNow(cancellationToken);
        return await Answer(output, $"night {status}", exitCode: status == "done" ? 0 : 1);
    }

    private static async Task<int> Answer(TextWriter output, string text, int exitCode)
    {
        await output.WriteLineAsync(text);
        return exitCode;
    }
}