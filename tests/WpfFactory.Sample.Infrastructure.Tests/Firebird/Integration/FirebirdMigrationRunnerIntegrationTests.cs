using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;
using WpfFactory.Sample.Infrastructure.Firebird.Customers;
using WpfFactory.Sample.Infrastructure.Firebird.Migrations;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

[Collection("FirebirdCustomerRepositoryIntegration")]
public sealed class FirebirdMigrationRunnerIntegrationTests
{
    [Fact]
    public async Task RunAsync_CreatesMetadataAndRegistersInitialMigration()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        await EnsureCustomerSchemaReadyAsync(context);
        await DeleteMigrationRecordAsync(context, "0001__create_customer.sql");

        var runner = new FirebirdMigrationRunner(context.MigrationsOptions);
        var result = await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, result.AppliedCount);
        Assert.Contains("0001__create_customer.sql", result.AppliedMigrationIds);
        Assert.True(await TableExistsAsync(context, "SCHEMA_MIGRATIONS"));
        Assert.True(await TableExistsAsync(context, "SCHEMA_LOCK"));
        Assert.True(await LockRowExistsAsync(context));
    }

    [Fact]
    public async Task RunAsync_WhenAlreadyApplied_SkipsInitialMigration()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        await EnsureCustomerSchemaReadyAsync(context);
        await DeleteMigrationRecordAsync(context, "0001__create_customer.sql");

        var runner = new FirebirdMigrationRunner(context.MigrationsOptions);
        _ = await runner.RunAsync(TestContext.Current.CancellationToken);

        var second = await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, second.AppliedCount);
        Assert.Equal(1, second.SkippedCount);
        Assert.Contains("0001__create_customer.sql", second.SkippedMigrationIds);
    }

    [Fact]
    public async Task RunAsync_WhenChecksumDiffers_Throws()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var migrationId = "0900__checksum_probe.sql";
        await DeleteMigrationRecordAsync(context, migrationId);

        var providerV1 = new FakeScriptProvider(
            CreateScript(migrationId, "EXECUTE BLOCK AS BEGIN END"));
        var providerV2 = new FakeScriptProvider(
            CreateScript(migrationId, "EXECUTE BLOCK AS BEGIN /* changed */ END"));

        var firstRunner = new FirebirdMigrationRunner(
            context.MigrationsOptions,
            context.ConnectionFactory,
            providerV1);
        _ = await firstRunner.RunAsync(TestContext.Current.CancellationToken);

        var secondRunner = new FirebirdMigrationRunner(
            context.MigrationsOptions,
            context.ConnectionFactory,
            providerV2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => secondRunner.RunAsync(TestContext.Current.CancellationToken));
    }

    private static FirebirdMigrationScript CreateScript(string id, string sql)
    {
        var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql)));
        return new FirebirdMigrationScript(id, sql, checksum);
    }

    private static async Task<TestContextData?> TryConfigureAsync()
    {
        var settings = FirebirdIntegrationSettings.FromEnvironment();
        if (!settings.IsConfigured)
        {
            return null;
        }
        if (!settings.HasBootstrapCredentials)
        {
            return null;
        }

        await FirebirdIntegrationDatabaseBootstrapper
            .EnsureReadyAsync(settings, TestContext.Current.CancellationToken);

        var migrationOptions = FirebirdIntegrationTestOptionsFactory.CreateBootstrapOptions(settings);
        if (!await CanCreateSchemaObjectsAsync(migrationOptions))
        {
            return null;
        }

        return new TestContextData(
            settings,
            migrationOptions,
            new FirebirdDbConnectionFactory());
    }

    private static async Task EnsureCustomerSchemaReadyAsync(TestContextData context)
    {
        if (await TableExistsAsync(context, "CUSTOMER"))
        {
            return;
        }

        if (!context.Settings.HasBootstrapCredentials)
        {
            throw new InvalidOperationException(
                "Bootstrap credentials are required to create CUSTOMER when it does not exist.");
        }

        var bootstrapOptions = FirebirdIntegrationTestOptionsFactory.CreateBootstrapOptions(context.Settings);
        await using var connection = context.ConnectionFactory.Create(bootstrapOptions);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = CustomerSchemaSql.EnsureCustomerTable;
        _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task DeleteMigrationRecordAsync(TestContextData context, string migrationId)
    {
        await using var connection = context.ConnectionFactory.Create(context.MigrationsOptions);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SCHEMA_MIGRATIONS WHERE MIGRATION_ID = @MIGRATION_ID";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@MIGRATION_ID";
        parameter.Value = migrationId;
        command.Parameters.Add(parameter);

        try
        {
            _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }
        catch
        {
            // Table may not exist before first migration run.
        }
    }

    private static async Task<bool> TableExistsAsync(TestContextData context, string tableName)
    {
        await using var connection = context.ConnectionFactory.Create(context.MigrationsOptions);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = @RELATION_NAME
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@RELATION_NAME";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);

        var scalar = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return scalar is not null and not DBNull;
    }

    private static async Task<bool> LockRowExistsAsync(TestContextData context)
    {
        await using var connection = context.ConnectionFactory.Create(context.MigrationsOptions);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM SCHEMA_LOCK
            WHERE LOCK_NAME = 'MIGRATIONS'
            """;

        try
        {
            var scalar = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
            return scalar is not null and not DBNull;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> CanCreateSchemaObjectsAsync(FirebirdConnectionOptions options)
    {
        var factory = new FirebirdDbConnectionFactory();
        await using var connection = factory.Create(options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        var tableName = $"TMP_MIGR_{Guid.NewGuid():N}".ToUpperInvariant();
        try
        {
            await using (var create = connection.CreateCommand())
            {
                create.CommandText = $"CREATE TABLE {tableName} (ID INTEGER)";
                _ = await create.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }

            await using var drop = connection.CreateCommand();
            drop.CommandText = $"DROP TABLE {tableName}";
            _ = await drop.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            return true;
        }
        catch
        {
            try
            {
                await using var drop = connection.CreateCommand();
                drop.CommandText = $"DROP TABLE {tableName}";
                _ = await drop.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }
            catch
            {
                // Best effort cleanup.
            }

            return false;
        }
    }

    private sealed record TestContextData(
        FirebirdIntegrationSettings Settings,
        FirebirdConnectionOptions MigrationsOptions,
        FirebirdDbConnectionFactory ConnectionFactory);

    private sealed class FakeScriptProvider : IFirebirdMigrationScriptProvider
    {
        private readonly IReadOnlyList<FirebirdMigrationScript> _scripts;

        public FakeScriptProvider(params FirebirdMigrationScript[] scripts)
        {
            _scripts = scripts;
        }

        public IReadOnlyList<FirebirdMigrationScript> GetScripts() => _scripts;
    }
}
