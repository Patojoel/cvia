using CvIa.Application.Identity.Commands.GrantAdminRole;
using CvIa.Application.Identity.Commands.PurgeDeletedAccount;
using CvIa.Application.Identity.Commands.RevokeAdminRole;
using CvIa.Application.Shared;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-070, UC-071 et UC-073 sur la vraie base, avec le vrai câblage (AddInfrastructure).</summary>
public sealed class AdminRolesAndAuditTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    private string _connectionString = null!;
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:CvIa"] = _connectionString })
            .Build();
        _services = new ServiceCollection().AddLogging().AddInfrastructure(configuration).BuildServiceProvider();
        await Execute($"INSERT INTO users (id, country_code, ui_language, phone_number, version) VALUES ('{UserId}', 'CM', 'fr', '+237612345678', 0)");
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task UC070_S1_granting_writes_the_role_and_one_journal_line_of_the_operator()
    {
        var response = await Send(new GrantAdminRoleCommand(UserId, null));

        Assert.True(response.IsGranted);
        Assert.Equal(1, await Count($"SELECT count(*) FROM user_admin_roles WHERE user_id = '{UserId}'"));
        Assert.Equal(1, await Count($"""
            SELECT count(*) FROM admin_audit_entries e JOIN admin_audit_changes c ON c.entry_id = e.id
            WHERE e.actor_id IS NULL AND e.action = 'admin_role.granted' AND e.target_id = '{UserId}' AND e.reason IS NULL
              AND c.field = 'is_admin' AND c.before = 'false' AND c.after = 'true'
            """));
    }

    [Fact]
    public async Task UC070_S5_UC071_the_role_is_granted_once_then_removed_and_both_facts_stay_in_the_journal()
    {
        await Send(new GrantAdminRoleCommand(null, "+237612345678"));
        await Send(new GrantAdminRoleCommand(UserId, null));
        Assert.Equal(1, await Count("SELECT count(*) FROM admin_audit_entries"));

        var revoked = await Send(new RevokeAdminRoleCommand(UserId, null));

        Assert.True(revoked.IsRevoked);
        Assert.Equal(0, await Count("SELECT count(*) FROM user_admin_roles"));
        Assert.Equal(2, await Count("SELECT count(*) FROM admin_audit_entries"));
        Assert.Equal(2, await Count($"SELECT version FROM users WHERE id = '{UserId}'"));
    }

    [Fact]
    public async Task UC073_S2_a_refused_grant_leaves_neither_role_nor_journal_line()
    {
        await Execute($"UPDATE users SET phone_number = NULL WHERE id = '{UserId}'");

        await Assert.ThrowsAsync<AdminRequiresVerifiedPhone>(() => Send(new GrantAdminRoleCommand(UserId, null)));

        Assert.Equal(0, await Count("SELECT count(*) FROM user_admin_roles"));
        Assert.Equal(0, await Count("SELECT count(*) FROM admin_audit_entries"));
    }

    [Theory]
    [InlineData("UPDATE admin_audit_entries SET action = 'admin_role.revoked'")]
    [InlineData("DELETE FROM admin_audit_entries")]
    [InlineData("UPDATE admin_audit_changes SET after = 'false'")]
    [InlineData("DELETE FROM admin_audit_changes")]
    public async Task UC073_R2_the_journal_cannot_be_changed_nor_erased(string statement)
    {
        await Send(new GrantAdminRoleCommand(UserId, null));

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => Execute(statement));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, refusal.SqlState);
        Assert.Equal(1, await Count("SELECT count(*) FROM admin_audit_changes WHERE after = 'true'"));
    }

    [Fact]
    public async Task UC073_the_database_refuses_an_action_outside_the_closed_list()
    {
        var refusal = await Assert.ThrowsAsync<PostgresException>(() => Execute(
            "INSERT INTO admin_audit_entries (id, action, target_id, occurred_at) VALUES (gen_random_uuid(), 'user.deleted', 'x', now())"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, refusal.SqlState);
    }

    [Fact]
    public async Task UC073_R5_the_journal_survives_the_erasure_of_the_account_and_the_role_does_not()
    {
        await Send(new GrantAdminRoleCommand(UserId, null));

        await Execute($"DELETE FROM users WHERE id = '{UserId}'");

        Assert.Equal(0, await Count("SELECT count(*) FROM user_admin_roles"));
        Assert.Equal(1, await Count($"SELECT count(*) FROM admin_audit_entries WHERE target_id = '{UserId}'"));
    }

    [Fact]
    public async Task UC071_R4_purging_an_admin_account_writes_the_revocation_in_the_journal()
    {
        await Send(new GrantAdminRoleCommand(UserId, null));
        await Execute($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{UserId}', now() - interval '31 days', 'sms')");

        var purged = await Send(new PurgeDeletedAccountCommand(UserId));

        Assert.True(purged.IsPurged);
        Assert.Equal(0, await Count("SELECT count(*) FROM users"));
        Assert.Equal(1, await Count($"SELECT count(*) FROM admin_audit_entries WHERE action = 'admin_role.revoked' AND actor_id IS NULL AND target_id = '{UserId}'"));
    }

    private async Task<TResponse> Send<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> Count(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken), System.Globalization.CultureInfo.InvariantCulture);
    }
}