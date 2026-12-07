namespace WpfFactory.Sample.Customers.Application;

public enum CustomerOperationStatus
{
    Success,
    CustomerNotFound,
    DuplicateTaxId,
    InvalidInput,
    ConcurrencyConflict
}

public enum CustomerInputField
{
    Id,
    Name,
    Email,
    Version
}

public sealed class CustomerOperationResult
{
    private CustomerOperationResult(
        CustomerOperationStatus status,
        CustomerDto? customer = null,
        CustomerInputField? invalidField = null)
    {
        Status = status;
        Customer = customer;
        InvalidField = invalidField;
    }

    public CustomerOperationStatus Status { get; }
    public CustomerDto? Customer { get; }
    public CustomerInputField? InvalidField { get; }

    internal static CustomerOperationResult Success(CustomerDto? customer = null) =>
        new(CustomerOperationStatus.Success, customer);

    internal static CustomerOperationResult NotFound() => new(CustomerOperationStatus.CustomerNotFound);

    internal static CustomerOperationResult Duplicate() => new(CustomerOperationStatus.DuplicateTaxId);

    internal static CustomerOperationResult Conflict() => new(CustomerOperationStatus.ConcurrencyConflict);

    internal static CustomerOperationResult Invalid(CustomerInputField field) =>
        new(CustomerOperationStatus.InvalidInput, invalidField: field);
}
