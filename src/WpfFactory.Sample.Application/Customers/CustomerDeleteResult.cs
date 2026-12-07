namespace WpfFactory.Sample.Customers.Application;

public enum CustomerDeleteResult
{
    Success,
    CustomerNotFound,
    ConcurrencyConflict
}
