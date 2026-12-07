using System.Data;
using System.Data.Common;
using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Domain.Customers;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;
using WpfFactory.Sample.Infrastructure.Firebird.Customers;
using WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Customers;

[CollectionDefinition(CollectionName, DisableParallelization = true)]
public sealed class FirebirdCustomerRepositoryIntegrationCollection
{
    public const string CollectionName = "FirebirdCustomerRepositoryIntegration";
}

[Collection(FirebirdCustomerRepositoryIntegrationCollection.CollectionName)]
public sealed class FirebirdCustomerRepositoryIntegrationTests
{
    private const string NamePrefix = "IT-CUSTOMER-";

    [Fact]
    public async Task SearchAsync_CaseInsensitiveAndAccentSensitive()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await SeedCustomerAsync(context, Customer.Rehydrate(Guid.NewGuid(), 1, $"{scope} Álvaro", $"{scope}-1"));
        await SeedCustomerAsync(context, Customer.Rehydrate(Guid.NewGuid(), 1, $"{scope} Alice", $"{scope}-2"));

        var caseInsensitive = await context.Repository.SearchAsync(
            new CustomerSearchCriteria(scope.ToLowerInvariant()),
            TestContext.Current.CancellationToken);
        var accentSensitive = await context.Repository.SearchAsync(
            new CustomerSearchCriteria($"{scope} alvaro"),
            TestContext.Current.CancellationToken);

        Assert.Equal(2, caseInsensitive.Count);
        Assert.Empty(accentSensitive);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var customer = await context.Repository.GetByIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.Null(customer);
    }

    [Fact]
    public async Task TaxIdExistsAsync_RespectsExcludedCustomerId()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        var customerId = Guid.NewGuid();
        var seededCustomer = Customer.Rehydrate(customerId, 1, $"{scope} Alice", $"{scope}-TAX");
        var taxId = seededCustomer.TaxId!;
        await SeedCustomerAsync(context, seededCustomer);

        var existsWithoutExclusion = await context.Repository.TaxIdExistsAsync(
            taxId,
            null,
            TestContext.Current.CancellationToken);
        var existsWithExclusion = await context.Repository.TaxIdExistsAsync(
            taxId,
            customerId,
            TestContext.Current.CancellationToken);

        Assert.True(existsWithoutExclusion);
        Assert.False(existsWithExclusion);
    }

    [Fact]
    public async Task InsertAsync_WhenDuplicateTaxId_ReturnsDuplicateTaxId()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        await context.Repository.InsertAsync(
            Customer.Rehydrate(Guid.NewGuid(), 1, $"{scope} Alice", $"{scope}-TAX"),
            TestContext.Current.CancellationToken);

        var duplicate = await context.Repository.InsertAsync(
            Customer.Rehydrate(Guid.NewGuid(), 1, $"{scope} Bob", $"{scope}-TAX"),
            TestContext.Current.CancellationToken);

        Assert.Equal(CustomerInsertResult.DuplicateTaxId, duplicate);
    }

    [Fact]
    public async Task InsertAsync_WhenValid_PersistsCustomer()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var customer = Customer.Rehydrate(Guid.NewGuid(), 1, $"{scope} Alice", $"{scope}-A1", $"{scope}@example.com", "123");
        var result = await context.Repository.InsertAsync(customer, TestContext.Current.CancellationToken);
        var stored = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerInsertResult.Success, result);
        var persisted = Assert.IsType<Customer>(stored);
        Assert.Equal(customer.Id, persisted.Id);
        Assert.Equal(1, persisted.Version);
        Assert.Equal($"{scope} Alice", persisted.Name);
        Assert.Equal(customer.TaxId, persisted.TaxId);
        Assert.Equal($"{scope}@example.com", persisted.Email);
        Assert.Equal("123", persisted.Phone);

        await DeleteScopedRowsAsync(context, scope);
    }

    [Fact]
    public async Task UpdateAsync_WhenMissing_ReturnsCustomerNotFound()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var result = await context.Repository.UpdateAsync(
            Customer.Rehydrate(Guid.NewGuid(), 1, "IT-CUSTOMER-MISSING"),
            TestContext.Current.CancellationToken);

        Assert.Equal(CustomerUpdateResult.CustomerNotFound, result);
    }

    [Fact]
    public async Task UpdateAsync_WhenVersionDiffers_ReturnsConcurrencyConflict()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var customerId = Guid.NewGuid();
        await SeedCustomerAsync(context, Customer.Rehydrate(customerId, 2, $"{scope} Alice", $"{scope}-TAX"));

        var stale = Customer.Rehydrate(customerId, 1, $"{scope} Alice Changed", $"{scope}-TAX");
        var result = await context.Repository.UpdateAsync(stale, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerUpdateResult.ConcurrencyConflict, result);
    }

    [Fact]
    public async Task UpdateAsync_WhenTaxIdDuplicated_ReturnsDuplicateTaxId()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        await SeedCustomerAsync(context, Customer.Rehydrate(firstId, 1, $"{scope} Alice", $"{scope}-A"));
        await SeedCustomerAsync(context, Customer.Rehydrate(secondId, 1, $"{scope} Bob", $"{scope}-B"));

        var update = Customer.Rehydrate(secondId, 1, $"{scope} Bob", $"{scope}-A");
        var result = await context.Repository.UpdateAsync(update, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerUpdateResult.DuplicateTaxId, result);
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndIncrementsVersion()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var customerId = Guid.NewGuid();
        await SeedCustomerAsync(context, Customer.Rehydrate(customerId, 3, $"{scope} Alice", $"{scope}-A"));
        var update = Customer.Rehydrate(customerId, 3, $"{scope} Alice Smith", $"{scope}-A", "alice@example.com", "999");

        var result = await context.Repository.UpdateAsync(update, TestContext.Current.CancellationToken);
        var stored = await context.Repository.GetByIdAsync(customerId, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerUpdateResult.Success, result);
        var persisted = Assert.IsType<Customer>(stored);
        Assert.Equal(4, persisted.Version);
        Assert.Equal($"{scope} Alice Smith", persisted.Name);
        Assert.Equal("alice@example.com", persisted.Email);
        Assert.Equal("999", persisted.Phone);
    }

    [Fact]
    public async Task DeleteAsync_WhenMissing_ReturnsCustomerNotFound()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var result = await context.Repository.DeleteAsync(Guid.NewGuid(), 1, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerDeleteResult.CustomerNotFound, result);
    }

    [Fact]
    public async Task DeleteAsync_WhenVersionDiffers_ReturnsConcurrencyConflict()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var customerId = Guid.NewGuid();
        await SeedCustomerAsync(context, Customer.Rehydrate(customerId, 2, $"{scope} Alice", $"{scope}-A"));

        var result = await context.Repository.DeleteAsync(customerId, 1, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerDeleteResult.ConcurrencyConflict, result);
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_RemovesCustomer()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var customerId = Guid.NewGuid();
        await SeedCustomerAsync(context, Customer.Rehydrate(customerId, 1, $"{scope} Alice", $"{scope}-A"));

        var result = await context.Repository.DeleteAsync(customerId, 1, TestContext.Current.CancellationToken);
        var deleted = await context.Repository.GetByIdAsync(customerId, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerDeleteResult.Success, result);
        Assert.Null(deleted);
    }

    private static async Task<TestContextData?> TryConfigureAsync()
    {
        var settings = FirebirdIntegrationSettings.FromEnvironment();
        if (!settings.IsConfigured)
        {
            return null;
        }

        await FirebirdIntegrationDatabaseBootstrapper
            .EnsureReadyAsync(settings, TestContext.Current.CancellationToken);

        var connectionOptions = FirebirdIntegrationTestOptionsFactory.CreateApplicationOptions(settings);
        var context = new TestContextData(
            new FirebirdCustomerRepository(connectionOptions),
            connectionOptions,
            new FirebirdDbConnectionFactory());

        if (!await EnsureCustomerSchemaReadyAsync(settings, context))
        {
            return null;
        }

        return context;
    }

    private static async Task DeleteScopedRowsAsync(TestContextData context, string scope)
    {
        await using var connection = context.ConnectionFactory.Create(context.Options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = FirebirdCustomerRepositoryTestSql.DeleteByNamePrefix;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@PREFIX";
        parameter.Value = scope;
        command.Parameters.Add(parameter);

        _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SeedCustomerAsync(
        TestContextData context,
        Customer customer)
    {
        await using var connection = context.ConnectionFactory.Create(context.Options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = FirebirdCustomerRepositoryTestSql.InsertSeedCustomer;
        AddParameter(command, "@ID", DbType.Guid, customer.Id);
        AddParameter(command, "@VERSION", DbType.Int64, customer.Version);
        AddParameter(command, "@NAME", DbType.String, customer.Name);
        AddParameter(command, "@TAX_ID", DbType.String, customer.TaxId);
        AddParameter(command, "@EMAIL", DbType.String, customer.Email);
        AddParameter(command, "@PHONE", DbType.String, customer.Phone);
        _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static void AddParameter(DbCommand command, string name, DbType type, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static string NewScope() => $"{NamePrefix}{Guid.NewGuid():N}"[..20];

    private static string ValidateIdentifier(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new InvalidOperationException("The identifier is required.");
        }

        var trimmed = identifier.Trim();
        if (trimmed.Any(ch => !char.IsLetterOrDigit(ch) && ch != '_' && ch != '$'))
        {
            throw new InvalidOperationException("The identifier contains unsupported characters.");
        }

        return trimmed;
    }

    private static async Task<bool> EnsureCustomerSchemaReadyAsync(
        FirebirdIntegrationSettings settings,
        TestContextData context)
    {
        if (await CustomerTableExistsAsync(context))
        {
            return true;
        }

        if (!settings.HasBootstrapCredentials)
        {
            return false;
        }

        var bootstrapOptions = FirebirdIntegrationTestOptionsFactory.CreateBootstrapOptions(settings);
        await using var bootstrapConnection = context.ConnectionFactory.Create(bootstrapOptions);
        await bootstrapConnection.OpenAsync(TestContext.Current.CancellationToken);

        await using (var ensureSchemaCommand = bootstrapConnection.CreateCommand())
        {
            ensureSchemaCommand.CommandText = CustomerSchemaSql.EnsureCustomerTable;
            _ = await ensureSchemaCommand.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        if (!string.Equals(settings.User, settings.BootstrapUser, StringComparison.OrdinalIgnoreCase))
        {
            var user = ValidateIdentifier(settings.User);
            await using var grantCommand = bootstrapConnection.CreateCommand();
            grantCommand.CommandText = $"GRANT SELECT, INSERT, UPDATE, DELETE ON CUSTOMER TO {user}";
            _ = await grantCommand.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        return await CustomerTableExistsAsync(context);
    }

    private static async Task<bool> CustomerTableExistsAsync(TestContextData context)
    {
        await using var connection = context.ConnectionFactory.Create(context.Options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = 'CUSTOMER'
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;

        var scalar = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return scalar is not null and not DBNull;
    }

    private sealed record TestContextData(
        FirebirdCustomerRepository Repository,
        FirebirdConnectionOptions Options,
        FirebirdDbConnectionFactory ConnectionFactory);
}
