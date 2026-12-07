using Xunit;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

public sealed class FirebirdGuidSmokeTests
{
    [Fact]
    public async Task Guid_RoundTrip_FromDotNet_ToFirebird_PreservesValue()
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

        var guidToWrite = Guid.NewGuid();
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = "INSERT INTO INFRA_SMOKE_TEST (NOTE) VALUES (UUID_TO_CHAR(@guid)) RETURNING ID";
        var guidParameter = insertCommand.CreateParameter();
        guidParameter.ParameterName = "@guid";
        guidParameter.Value = guidToWrite;
        insertCommand.Parameters.Add(guidParameter);

        var insertedId = Convert.ToInt64(await insertCommand.ExecuteScalarAsync(cancellationToken));

        await using var readCommand = connection.CreateCommand();
        readCommand.Transaction = transaction;
        readCommand.CommandText = "SELECT CHAR_TO_UUID(NOTE) FROM INFRA_SMOKE_TEST WHERE ID = @id";
        var idParameter = readCommand.CreateParameter();
        idParameter.ParameterName = "@id";
        idParameter.Value = insertedId;
        readCommand.Parameters.Add(idParameter);

        var guidFromDatabase = ConvertToGuid(await readCommand.ExecuteScalarAsync(cancellationToken));
        Assert.Equal(guidToWrite, guidFromDatabase);

        await transaction.RollbackAsync(cancellationToken);
    }

    [Fact]
    public async Task Guid_RoundTrip_UsingFirebirdUuidFunctions_PreservesValue()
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

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var generateCommand = connection.CreateCommand();
        generateCommand.Transaction = transaction;
        generateCommand.CommandText = "SELECT UUID_TO_CHAR(GEN_UUID()) FROM RDB$DATABASE";
        var generatedUuidText = Convert.ToString(await generateCommand.ExecuteScalarAsync(cancellationToken));
        Assert.False(string.IsNullOrWhiteSpace(generatedUuidText));
        var generatedGuid = Guid.Parse(generatedUuidText!);

        await using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = "INSERT INTO INFRA_SMOKE_TEST (NOTE) VALUES (@note) RETURNING ID";
        var noteParameter = insertCommand.CreateParameter();
        noteParameter.ParameterName = "@note";
        noteParameter.Value = generatedUuidText!;
        insertCommand.Parameters.Add(noteParameter);
        var insertedId = Convert.ToInt64(await insertCommand.ExecuteScalarAsync(cancellationToken));

        await using var readAsGuidCommand = connection.CreateCommand();
        readAsGuidCommand.Transaction = transaction;
        readAsGuidCommand.CommandText = "SELECT CHAR_TO_UUID(NOTE) FROM INFRA_SMOKE_TEST WHERE ID = @id";
        var idParameter = readAsGuidCommand.CreateParameter();
        idParameter.ParameterName = "@id";
        idParameter.Value = insertedId;
        readAsGuidCommand.Parameters.Add(idParameter);
        var guidFromDatabase = ConvertToGuid(await readAsGuidCommand.ExecuteScalarAsync(cancellationToken));
        Assert.Equal(generatedGuid, guidFromDatabase);

        await using var readAsTextCommand = connection.CreateCommand();
        readAsTextCommand.Transaction = transaction;
        readAsTextCommand.CommandText = "SELECT UUID_TO_CHAR(CHAR_TO_UUID(NOTE)) FROM INFRA_SMOKE_TEST WHERE ID = @id";
        var idTextParameter = readAsTextCommand.CreateParameter();
        idTextParameter.ParameterName = "@id";
        idTextParameter.Value = insertedId;
        readAsTextCommand.Parameters.Add(idTextParameter);
        var roundTripText = Convert.ToString(await readAsTextCommand.ExecuteScalarAsync(cancellationToken));
        Assert.Equal(generatedUuidText, roundTripText, StringComparer.OrdinalIgnoreCase);

        await transaction.RollbackAsync(cancellationToken);
    }

    private static Guid ConvertToGuid(object? value)
    {
        return value switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            byte[] bytes when bytes.Length == 16 => new Guid(bytes),
            _ => throw new InvalidOperationException($"Unexpected GUID database type: {value?.GetType().FullName ?? "<null>"}")
        };
    }
}
