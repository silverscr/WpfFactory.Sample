using WpfFactory.Sample.Domain.Customers;

namespace WpfFactory.Sample.Customers.Application;

public sealed class CustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<IReadOnlyList<CustomerDto>> SearchAsync(
        string? term,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedTerm = string.IsNullOrWhiteSpace(term) ? null : term.Trim();
        var customers = await _repository.SearchAsync(
            new CustomerSearchCriteria(normalizedTerm), cancellationToken).ConfigureAwait(false);
        return customers.Select(ToDto).ToArray();
    }

    public async Task<CustomerOperationResult> CreateAsync(
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        Customer customer;
        try
        {
            customer = Customer.Create(input.Name, input.TaxId, input.Email, input.Phone);
        }
        catch (ArgumentException exception) when (IsInputError(exception))
        {
            return InvalidInput(exception);
        }

        if (customer.TaxId is not null &&
            await _repository.TaxIdExistsAsync(customer.TaxId, null, cancellationToken).ConfigureAwait(false))
        {
            return CustomerOperationResult.Duplicate();
        }

        var result = await _repository.InsertAsync(customer, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            CustomerInsertResult.Success => CustomerOperationResult.Success(ToDto(customer)),
            CustomerInsertResult.DuplicateTaxId => CustomerOperationResult.Duplicate(),
            _ => throw new InvalidOperationException("The repository returned an unknown insert result.")
        };
    }

    public async Task<CustomerOperationResult> UpdateAsync(
        Guid id,
        long expectedVersion,
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);
        if (id == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(CustomerInputField.Id);
        }
        if (expectedVersion < 1)
        {
            return CustomerOperationResult.Invalid(CustomerInputField.Version);
        }

        var customer = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return CustomerOperationResult.NotFound();
        }
        if (customer.Version != expectedVersion)
        {
            return CustomerOperationResult.Conflict();
        }
        if (expectedVersion == long.MaxValue)
        {
            return CustomerOperationResult.Invalid(CustomerInputField.Version);
        }

        try
        {
            customer.Update(input.Name, input.TaxId, input.Email, input.Phone);
        }
        catch (ArgumentException exception) when (IsInputError(exception))
        {
            return InvalidInput(exception);
        }

        if (customer.TaxId is not null &&
            await _repository.TaxIdExistsAsync(customer.TaxId, id, cancellationToken).ConfigureAwait(false))
        {
            return CustomerOperationResult.Duplicate();
        }

        var result = await _repository.UpdateAsync(customer, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            CustomerUpdateResult.Success => CustomerOperationResult.Success(ToDto(customer) with { Version = expectedVersion + 1 }),
            CustomerUpdateResult.CustomerNotFound => CustomerOperationResult.NotFound(),
            CustomerUpdateResult.DuplicateTaxId => CustomerOperationResult.Duplicate(),
            CustomerUpdateResult.ConcurrencyConflict => CustomerOperationResult.Conflict(),
            _ => throw new InvalidOperationException("The repository returned an unknown update result.")
        };
    }

    public async Task<CustomerOperationResult> DeleteAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (id == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(CustomerInputField.Id);
        }
        if (expectedVersion < 1)
        {
            return CustomerOperationResult.Invalid(CustomerInputField.Version);
        }

        var result = await _repository.DeleteAsync(id, expectedVersion, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            CustomerDeleteResult.Success => CustomerOperationResult.Success(),
            CustomerDeleteResult.CustomerNotFound => CustomerOperationResult.NotFound(),
            CustomerDeleteResult.ConcurrencyConflict => CustomerOperationResult.Conflict(),
            _ => throw new InvalidOperationException("The repository returned an unknown delete result.")
        };
    }

    private static CustomerDto ToDto(Customer customer) =>
        new(customer.Id, customer.Version, customer.Name, customer.TaxId, customer.Email, customer.Phone);

    private static bool IsInputError(ArgumentException exception) =>
        exception.ParamName is "name" or "email";

    private static CustomerOperationResult InvalidInput(ArgumentException exception) =>
        CustomerOperationResult.Invalid(exception.ParamName == "name"
            ? CustomerInputField.Name
            : CustomerInputField.Email);
}
