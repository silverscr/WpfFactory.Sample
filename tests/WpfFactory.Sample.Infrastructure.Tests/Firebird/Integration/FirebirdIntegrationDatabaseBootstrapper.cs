using System.Data.Common;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

internal static class FirebirdIntegrationDatabaseBootstrapper
{
    public static async Task EnsureReadyAsync(
        FirebirdIntegrationSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        EnsureAppUserSafety(settings);

        var factory = new FirebirdDbConnectionFactory();
        if (settings.HasBootstrapCredentials)
        {
            var bootstrapOptions = FirebirdIntegrationTestOptionsFactory.CreateBootstrapOptions(settings);
            await using var bootstrapConnection = factory.Create(bootstrapOptions);
            await bootstrapConnection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await ExecuteNonQueryAsync(
                bootstrapConnection,
                FirebirdSqlSmokeScripts.EnsureSmokeTable,
                cancellationToken).ConfigureAwait(false);

            if (!string.Equals(settings.User, settings.BootstrapUser, StringComparison.OrdinalIgnoreCase))
            {
                var grantSql = BuildGrantSql(settings.User!);
                await ExecuteNonQueryAsync(bootstrapConnection, grantSql, cancellationToken).ConfigureAwait(false);
            }
        }

        var appOptions = FirebirdIntegrationTestOptionsFactory.CreateApplicationOptions(settings);
        await using var appConnection = factory.Create(appOptions);
        await appConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(appConnection, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException(
                "Table INFRA_SMOKE_TEST was not found. Configure bootstrap credentials or create the smoke table beforehand.");
        }
    }

    private static void EnsureAppUserSafety(FirebirdIntegrationSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.User))
        {
            return;
        }

        if (string.Equals(settings.User, "SYSDBA", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Integration tests must run with a non-admin app user. Configure {FirebirdIntegrationSettings.UserVariable} with APP_DEV (or equivalent).");
        }
    }

    private static async Task<bool> TableExistsAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = 'INFRA_SMOKE_TEST'
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;

        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }

    private static async Task ExecuteNonQueryAsync(
        DbConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string BuildGrantSql(string user)
    {
        if (string.IsNullOrWhiteSpace(user))
        {
            throw new InvalidOperationException("App user is required for GRANT.");
        }

        var normalizedUser = user.Trim();
        if (normalizedUser.Any(ch => !char.IsLetterOrDigit(ch) && ch != '_' && ch != '$'))
        {
            throw new InvalidOperationException("App user contains unsupported characters for GRANT.");
        }
        return $"GRANT SELECT, INSERT, UPDATE, DELETE ON INFRA_SMOKE_TEST TO {normalizedUser}";
    }
}
