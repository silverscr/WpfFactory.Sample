using System.Data;
using System.Data.Common;

namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

internal sealed class FirebirdMigrationLock : IAsyncDisposable
{
    private const string LockName = "MIGRATIONS";
    private readonly DbConnection _connection;
    private DbTransaction? _transaction;
    private bool _isHeld;

    public FirebirdMigrationLock(DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        _connection = connection;
    }

    public async Task AcquireAsync(CancellationToken cancellationToken)
    {
        if (_isHeld)
        {
            throw new InvalidOperationException("The migration lock is already held.");
        }

        _transaction = await _connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            .ConfigureAwait(false);

        await using var command = _connection.CreateCommand();
        command.Transaction = _transaction;
        command.CommandText = """
            UPDATE SCHEMA_LOCK
            SET OWNER = CURRENT_USER,
                ACQUIRED_AT_UTC = CURRENT_TIMESTAMP
            WHERE LOCK_NAME = @LOCK_NAME
            """;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@LOCK_NAME";
        parameter.DbType = DbType.String;
        parameter.Value = LockName;
        command.Parameters.Add(parameter);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affectedRows != 1)
        {
            await DisposeAsync().ConfigureAwait(false);
            throw new InvalidOperationException("Unable to acquire migration lock.");
        }

        _isHeld = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is null)
        {
            return;
        }

        try
        {
            await _transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve original execution flow.
        }
        finally
        {
            await _transaction.DisposeAsync().ConfigureAwait(false);
            _transaction = null;
            _isHeld = false;
        }
    }
}
