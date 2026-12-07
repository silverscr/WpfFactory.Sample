using System.Data.Common;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

internal sealed class FirebirdRestoreValidationProbe : IRestoreValidationProbe
{
    private readonly FirebirdConnectionOptions _options;
    private readonly FirebirdDbConnectionFactory _connectionFactory;

    public FirebirdRestoreValidationProbe(
        FirebirdConnectionOptions options,
        FirebirdDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _options = options;
        _connectionFactory = connectionFactory;
    }

    public async Task<RestoreValidationResult> ValidateAsync(string databaseAlias, CancellationToken cancellationToken)
    {
        var targetOptions = new FirebirdConnectionOptions
        {
            Host = _options.Host,
            Port = _options.Port,
            DatabaseAlias = databaseAlias,
            User = _options.User,
            Password = _options.Password,
            Charset = _options.Charset
        };

        await using var connection = _connectionFactory.Create(targetOptions);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        if (!await SchemaMigrationsTableExistsAsync(connection, cancellationToken).ConfigureAwait(false))
        {
            return new RestoreValidationResult(false, 0, "SCHEMA_MIGRATIONS table was not found after restore.");
        }

        var migrationCount = await CountMigrationsAsync(connection, cancellationToken).ConfigureAwait(false);
        return new RestoreValidationResult(true, migrationCount, $"Restore validated with {migrationCount} migration record(s).");
    }

    private static async Task<bool> SchemaMigrationsTableExistsAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = 'SCHEMA_MIGRATIONS'
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;

        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }

    private static async Task<int> CountMigrationsAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM SCHEMA_MIGRATIONS";
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }
}
