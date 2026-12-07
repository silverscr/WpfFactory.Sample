using WpfFactory.Sample.Customers.Application;

namespace WpfFactory.Sample.Wpf.Customers.Services;

public enum CustomerOperationOutcomeStatus
{
    Success,
    CustomerNotFound,
    DuplicateTaxId,
    InvalidInput,
    ConcurrencyConflict
}

public sealed record CustomerOperationOutcome(
    CustomerOperationOutcomeStatus Status,
    CustomerDto? Customer,
    CustomerInputField? InvalidField)
{
    public static CustomerOperationOutcome FromApplication(CustomerOperationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new CustomerOperationOutcome(
            (CustomerOperationOutcomeStatus)result.Status,
            result.Customer,
            result.InvalidField);
    }
}
