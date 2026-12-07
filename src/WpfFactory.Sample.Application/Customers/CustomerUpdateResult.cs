namespace WpfFactory.Sample.Customers.Application;

public enum CustomerUpdateResult
{
    Success,
    CustomerNotFound,
    DuplicateTaxId,
    ConcurrencyConflict
}
