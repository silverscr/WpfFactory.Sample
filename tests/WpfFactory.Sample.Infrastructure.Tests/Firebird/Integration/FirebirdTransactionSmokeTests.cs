using Xunit;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

public sealed class FirebirdTransactionSmokeTests
{
    [Fact]
    public async Task Transaction_Rollback_RevertsInsertedRow()
    {
        var settings = FirebirdIntegrationSettings.FromEnvironment();
        if (!settings.IsConfigured)
        {
            return;
        }

        var cancellationToken = TestContext.Current.CancellationToken;
        await FirebirdIntegrationDatabaseBootstrapper.EnsureReadyAsync(settings, cancellationToken);

        var options = FirebirdIntegrationTestOptionsFactory.CreateApplicationOptions(settings);
        var connectionFactory = new FirebirdDbConnectionFactory();
        await using var connection = connectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        long insertedId;
        await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
        {
            await using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText = "INSERT INTO INFRA_SMOKE_TEST (NOTE) VALUES (@note) RETURNING ID";
            var noteParameter = insertCommand.CreateParameter();
            noteParameter.ParameterName = "@note";
            noteParameter.Value = $"tx-smoke-{Guid.NewGuid():N}";
            insertCommand.Parameters.Add(noteParameter);
            insertedId = Convert.ToInt64(await insertCommand.ExecuteScalarAsync(cancellationToken));

            await using var readInsideTransactionCommand = connection.CreateCommand();
            readInsideTransactionCommand.Transaction = transaction;
            readInsideTransactionCommand.CommandText = "SELECT COUNT(*) FROM INFRA_SMOKE_TEST WHERE ID = @id";
            var idInsideTransaction = readInsideTransactionCommand.CreateParameter();
            idInsideTransaction.ParameterName = "@id";
            idInsideTransaction.Value = insertedId;
            readInsideTransactionCommand.Parameters.Add(idInsideTransaction);

            var countInsideTransaction = Convert.ToInt64(
                await readInsideTransactionCommand.ExecuteScalarAsync(cancellationToken));
            Assert.Equal(1, countInsideTransaction);

            await transaction.RollbackAsync(cancellationToken);
        }

        await using var readAfterRollbackCommand = connection.CreateCommand();
        readAfterRollbackCommand.CommandText = "SELECT COUNT(*) FROM INFRA_SMOKE_TEST WHERE ID = @id";
        var idAfterRollback = readAfterRollbackCommand.CreateParameter();
        idAfterRollback.ParameterName = "@id";
        idAfterRollback.Value = insertedId;
        readAfterRollbackCommand.Parameters.Add(idAfterRollback);

        var countAfterRollback = Convert.ToInt64(
            await readAfterRollbackCommand.ExecuteScalarAsync(cancellationToken));
        Assert.Equal(0, countAfterRollback);
    }
}
