using System.Data;
using System.Data.Common;
using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Domain.Customers;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Firebird.Customers;

public sealed class FirebirdCustomerRepository : ICustomerRepository
{
    private const string SearchSql = """
        SELECT UUID_TO_CHAR(ID), VERSION, NAME, TAX_ID, EMAIL, PHONE
        FROM CUSTOMER
        WHERE (@TERM IS NULL)
           OR (NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI)
           OR (TAX_ID IS NOT NULL AND TAX_ID COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI)
        ORDER BY NAME COLLATE UNICODE_CI, ID
        """;

    private const string GetByIdSql = """
        SELECT UUID_TO_CHAR(ID), VERSION, NAME, TAX_ID, EMAIL, PHONE
        FROM CUSTOMER
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
        """;

    private const string TaxIdExistsSql = """
        SELECT 1
        FROM CUSTOMER
        WHERE TAX_ID = @TAX_ID
          AND (@EXCLUDED_ID IS NULL OR ID <> CAST(@EXCLUDED_ID AS CHAR(16) CHARACTER SET OCTETS))
        ROWS 1
        """;

    private const string InsertSql = """
        INSERT INTO CUSTOMER (ID, VERSION, NAME, TAX_ID, EMAIL, PHONE)
        VALUES (
            CAST(@ID AS CHAR(16) CHARACTER SET OCTETS),
            @VERSION,
            @NAME,
            @TAX_ID,
            @EMAIL,
            @PHONE
        )
        """;

    private const string UpdateSql = """
        UPDATE CUSTOMER
        SET VERSION = VERSION + 1,
            NAME = @NAME,
            TAX_ID = @TAX_ID,
            EMAIL = @EMAIL,
            PHONE = @PHONE
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string DeleteSql = """
        DELETE FROM CUSTOMER
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string CustomerExistsSql = """
        SELECT 1
        FROM CUSTOMER
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
        ROWS 1
        """;

    private readonly FirebirdConnectionOptions _options;
    private readonly FirebirdDbConnectionFactory _connectionFactory;

    public FirebirdCustomerRepository(FirebirdConnectionOptions options)
        : this(options, new FirebirdDbConnectionFactory())
    {
    }

    internal FirebirdCustomerRepository(
        FirebirdConnectionOptions options,
        FirebirdDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(connectionFactory);

        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);
        _options = options;
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Customer>> SearchAsync(
        CustomerSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(criteria);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = SearchSql;
        AddParameter(command, "@TERM", DbType.String, criteria.Term);

        var customers = new List<Customer>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            customers.Add(MapCustomer(reader));
        }

        return customers;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = GetByIdSql;
        AddParameter(command, "@ID", DbType.Guid, id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return MapCustomer(reader);
    }

    public async Task<bool> TaxIdExistsAsync(
        string normalizedTaxId,
        Guid? excludedCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(normalizedTaxId))
        {
            throw new ArgumentException("Tax ID is required.", nameof(normalizedTaxId));
        }

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = TaxIdExistsSql;
        AddParameter(command, "@TAX_ID", DbType.String, normalizedTaxId);
        AddParameter(command, "@EXCLUDED_ID", DbType.Guid, excludedCustomerId);

        var exists = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return exists is not null and not DBNull;
    }

    public async Task<CustomerInsertResult> InsertAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(customer);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = InsertSql;
            AddParameter(command, "@ID", DbType.Guid, customer.Id);
            AddParameter(command, "@VERSION", DbType.Int64, customer.Version);
            AddParameter(command, "@NAME", DbType.String, customer.Name);
            AddParameter(command, "@TAX_ID", DbType.String, customer.TaxId);
            AddParameter(command, "@EMAIL", DbType.String, customer.Email);
            AddParameter(command, "@PHONE", DbType.String, customer.Phone);

            _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerInsertResult.Success;
        }
        catch (FbException exception) when (IsUniqueConstraintViolation(exception))
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            return CustomerInsertResult.DuplicateTaxId;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerUpdateResult> UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(customer);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = UpdateSql;
            AddParameter(command, "@ID", DbType.Guid, customer.Id);
            AddParameter(command, "@EXPECTED_VERSION", DbType.Int64, customer.Version);
            AddParameter(command, "@NAME", DbType.String, customer.Name);
            AddParameter(command, "@TAX_ID", DbType.String, customer.TaxId);
            AddParameter(command, "@EMAIL", DbType.String, customer.Email);
            AddParameter(command, "@PHONE", DbType.String, customer.Phone);

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows == 1)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return CustomerUpdateResult.Success;
            }

            var exists = await CustomerExistsAsync(connection, transaction, customer.Id, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return exists
                ? CustomerUpdateResult.ConcurrencyConflict
                : CustomerUpdateResult.CustomerNotFound;
        }
        catch (FbException exception) when (IsUniqueConstraintViolation(exception))
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            return CustomerUpdateResult.DuplicateTaxId;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerDeleteResult> DeleteAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = DeleteSql;
            AddParameter(command, "@ID", DbType.Guid, id);
            AddParameter(command, "@EXPECTED_VERSION", DbType.Int64, expectedVersion);

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows == 1)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return CustomerDeleteResult.Success;
            }

            var exists = await CustomerExistsAsync(connection, transaction, id, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return exists
                ? CustomerDeleteResult.ConcurrencyConflict
                : CustomerDeleteResult.CustomerNotFound;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private static Customer MapCustomer(DbDataReader reader)
    {
        var idText = reader.GetString(0);
        var version = reader.GetInt64(1);
        var name = reader.GetString(2);
        var taxId = reader.IsDBNull(3) ? null : reader.GetString(3);
        var email = reader.IsDBNull(4) ? null : reader.GetString(4);
        var phone = reader.IsDBNull(5) ? null : reader.GetString(5);

        return Customer.Rehydrate(Guid.Parse(idText), version, name, taxId, email, phone);
    }

    private static async Task<bool> CustomerExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var existsCommand = connection.CreateCommand();
        existsCommand.Transaction = transaction;
        existsCommand.CommandText = CustomerExistsSql;
        AddParameter(existsCommand, "@ID", DbType.Guid, id);

        var exists = await existsCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return exists is not null and not DBNull;
    }

    private static async Task TryRollbackAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Preserve original failure.
        }
    }

    private static DbParameter AddParameter(
        DbCommand command,
        string name,
        DbType dbType,
        object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = dbType;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
        return parameter;
    }

    private static bool IsUniqueConstraintViolation(FbException exception)
    {
        if (exception.ErrorCode is 335544665 or -803)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(exception.Message) &&
            exception.Message.Contains("unique index", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (exception.Errors is null)
        {
            return false;
        }

        return exception.Errors.Cast<FbError>().Any(error =>
            error.Number is 335544665 or -803 ||
            (!string.IsNullOrWhiteSpace(error.Message) &&
             error.Message.Contains("unique index", StringComparison.OrdinalIgnoreCase)));
    }
}
