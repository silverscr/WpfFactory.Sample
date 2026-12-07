using System.Data;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

public sealed class FirebirdMigrationRunner
{
    private readonly FirebirdConnectionOptions _options;
    private readonly FirebirdDbConnectionFactory _connectionFactory;
    private readonly IFirebirdMigrationScriptProvider _scriptProvider;

    public FirebirdMigrationRunner(FirebirdConnectionOptions options)
        : this(
            options,
            new FirebirdDbConnectionFactory(),
            new EmbeddedFirebirdMigrationScriptProvider())
    {
    }

    internal FirebirdMigrationRunner(
        FirebirdConnectionOptions options,
        FirebirdDbConnectionFactory connectionFactory,
        IFirebirdMigrationScriptProvider scriptProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(scriptProvider);

        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);
        _options = options;
        _connectionFactory = connectionFactory;
        _scriptProvider = scriptProvider;
    }

    public async Task<FirebirdMigrationRunResult> RunAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var scripts = _scriptProvider.GetScripts();

        await using var operationalConnection = _connectionFactory.Create(_options);
        await operationalConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureMigrationInfrastructureAsync(operationalConnection, cancellationToken).ConfigureAwait(false);

        await using var lockConnection = _connectionFactory.Create(_options);
        await lockConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureMigrationInfrastructureAsync(lockConnection, cancellationToken).ConfigureAwait(false);
        await using var migrationLock = new FirebirdMigrationLock(lockConnection);
        await migrationLock.AcquireAsync(cancellationToken).ConfigureAwait(false);

        var appliedMigrations = await ReadAppliedMigrationsAsync(operationalConnection, cancellationToken).ConfigureAwait(false);

        var applied = new List<string>();
        var skipped = new List<string>();
        foreach (var script in scripts)
        {
            if (appliedMigrations.TryGetValue(script.Id, out var checksum))
            {
                if (!string.Equals(checksum, script.ChecksumSha256, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Migration '{script.Id}' was already applied with a different checksum.");
                }

                skipped.Add(script.Id);
                continue;
            }

            var elapsed = await TryBaselineOrExecuteMigrationAsync(
                    operationalConnection,
                    script,
                    cancellationToken)
                .ConfigureAwait(false);
            await RegisterAppliedMigrationAsync(operationalConnection, script, elapsed, cancellationToken).ConfigureAwait(false);
            applied.Add(script.Id);
            appliedMigrations[script.Id] = script.ChecksumSha256;
        }

        return new FirebirdMigrationRunResult(applied.Count, skipped.Count, applied, skipped);
    }

    private static async Task<int> TryBaselineOrExecuteMigrationAsync(
        System.Data.Common.DbConnection connection,
        FirebirdMigrationScript script,
        CancellationToken cancellationToken)
    {
        if (string.Equals(script.Id, "0001__create_customer.sql", StringComparison.Ordinal) &&
            await CustomerSchemaAlreadyPresentAsync(connection, cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        return await ExecuteMigrationAsync(connection, script, cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureMigrationInfrastructureAsync(
        System.Data.Common.DbConnection connection,
        CancellationToken cancellationToken)
    {
        await ExecuteNonQueryAsync(connection, FirebirdMigrationSql.EnsureSchemaMigrationsTable, cancellationToken)
            .ConfigureAwait(false);
        await ExecuteNonQueryAsync(connection, FirebirdMigrationSql.EnsureSchemaLockTable, cancellationToken)
            .ConfigureAwait(false);
        await ExecuteNonQueryAsync(connection, FirebirdMigrationSql.EnsureMigrationsLockRow, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<Dictionary<string, string>> ReadAppliedMigrationsAsync(
        System.Data.Common.DbConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = FirebirdMigrationSql.SelectAppliedMigrations;

        var applied = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            applied[reader.GetString(0)] = reader.GetString(1);
        }

        return applied;
    }

    private static async Task<int> ExecuteMigrationAsync(
        System.Data.Common.DbConnection connection,
        FirebirdMigrationScript script,
        CancellationToken cancellationToken)
    {
        var startedAt = DateTime.UtcNow;
        await using var transaction = await connection.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken)
            .ConfigureAwait(false);
        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = script.Sql;
            _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                // Preserve original failure.
            }

            throw;
        }

        var elapsed = (DateTime.UtcNow - startedAt).TotalMilliseconds;
        return Convert.ToInt32(Math.Clamp(elapsed, 0, int.MaxValue));
    }

    private static async Task RegisterAppliedMigrationAsync(
        System.Data.Common.DbConnection connection,
        FirebirdMigrationScript script,
        int elapsedMilliseconds,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = FirebirdMigrationSql.InsertAppliedMigration;
        AddParameter(command, "@MIGRATION_ID", DbType.String, script.Id);
        AddParameter(command, "@CHECKSUM_SHA256", DbType.String, script.ChecksumSha256);
        AddParameter(command, "@EXECUTION_MS", DbType.Int32, elapsedMilliseconds);
        _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task ExecuteNonQueryAsync(
        System.Data.Common.DbConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddParameter(System.Data.Common.DbCommand command, string name, DbType type, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static async Task<bool> CustomerSchemaAlreadyPresentAsync(
        System.Data.Common.DbConnection connection,
        CancellationToken cancellationToken)
    {
        return await RelationExistsAsync(connection, "CUSTOMER", cancellationToken).ConfigureAwait(false) &&
               await IndexExistsAsync(connection, "UX_CUSTOMER_TAX_ID", cancellationToken).ConfigureAwait(false) &&
               await IndexExistsAsync(connection, "IX_CUSTOMER_NAME", cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> RelationExistsAsync(
        System.Data.Common.DbConnection connection,
        string relationName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = @RELATION_NAME
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;
        AddParameter(command, "@RELATION_NAME", DbType.String, relationName);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }

    private static async Task<bool> IndexExistsAsync(
        System.Data.Common.DbConnection connection,
        string indexName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$INDICES
            WHERE RDB$INDEX_NAME = @INDEX_NAME
            """;
        AddParameter(command, "@INDEX_NAME", DbType.String, indexName);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }
}
