using WpfFactory.Sample.Customers.Application;

namespace WpfFactory.Sample.Wpf.Customers.Services;

public interface ICustomerAppService
{
    Task<IReadOnlyList<CustomerDto>> SearchAsync(string? term, CancellationToken cancellationToken = default);

    Task<CustomerOperationOutcome> CreateAsync(
        CustomerInput input,
        CancellationToken cancellationToken = default);

    Task<CustomerOperationOutcome> UpdateAsync(
        Guid id,
        long expectedVersion,
        CustomerInput input,
        CancellationToken cancellationToken = default);

    Task<CustomerOperationOutcome> DeleteAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken = default);
}
