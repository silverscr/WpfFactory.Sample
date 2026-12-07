using WpfFactory.Sample.Customers.Application;

namespace WpfFactory.Sample.Wpf.Customers.Services;

public sealed class CustomerAppService : ICustomerAppService
{
    private readonly CustomerService _service;

    public CustomerAppService(CustomerService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    public Task<IReadOnlyList<CustomerDto>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        return _service.SearchAsync(term, cancellationToken);
    }

    public async Task<CustomerOperationOutcome> CreateAsync(
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.CreateAsync(input, cancellationToken).ConfigureAwait(false);
        return CustomerOperationOutcome.FromApplication(result);
    }

    public async Task<CustomerOperationOutcome> UpdateAsync(
        Guid id,
        long expectedVersion,
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.UpdateAsync(id, expectedVersion, input, cancellationToken).ConfigureAwait(false);
        return CustomerOperationOutcome.FromApplication(result);
    }

    public async Task<CustomerOperationOutcome> DeleteAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.DeleteAsync(id, expectedVersion, cancellationToken).ConfigureAwait(false);
        return CustomerOperationOutcome.FromApplication(result);
    }
}
