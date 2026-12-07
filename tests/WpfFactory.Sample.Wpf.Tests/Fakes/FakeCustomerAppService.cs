using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Wpf.Customers.Services;

namespace WpfFactory.Sample.Wpf.Tests.Fakes;

internal sealed class FakeCustomerAppService : ICustomerAppService
{
    public List<string?> SearchTerms { get; } = new();
    public List<(Guid Id, long Version, CustomerInput Input)> UpdateCalls { get; } = new();
    public List<CustomerInput> CreateCalls { get; } = new();
    public List<(Guid Id, long Version)> DeleteCalls { get; } = new();

    public Func<string?, CancellationToken, Task<IReadOnlyList<CustomerDto>>> SearchHandler { get; set; } =
        (_, _) => Task.FromResult<IReadOnlyList<CustomerDto>>([]);

    public Func<CustomerInput, CancellationToken, Task<CustomerOperationOutcome>> CreateHandler { get; set; } =
        (_, _) => Task.FromResult(new CustomerOperationOutcome(CustomerOperationOutcomeStatus.Success, null, null));

    public Func<Guid, long, CustomerInput, CancellationToken, Task<CustomerOperationOutcome>> UpdateHandler { get; set; } =
        (_, _, _, _) => Task.FromResult(new CustomerOperationOutcome(CustomerOperationOutcomeStatus.Success, null, null));

    public Func<Guid, long, CancellationToken, Task<CustomerOperationOutcome>> DeleteHandler { get; set; } =
        (_, _, _) => Task.FromResult(new CustomerOperationOutcome(CustomerOperationOutcomeStatus.Success, null, null));

    public async Task<IReadOnlyList<CustomerDto>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        SearchTerms.Add(term);
        return await SearchHandler(term, cancellationToken);
    }

    public async Task<CustomerOperationOutcome> CreateAsync(CustomerInput input, CancellationToken cancellationToken = default)
    {
        CreateCalls.Add(input);
        return await CreateHandler(input, cancellationToken);
    }

    public async Task<CustomerOperationOutcome> UpdateAsync(
        Guid id,
        long expectedVersion,
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        UpdateCalls.Add((id, expectedVersion, input));
        return await UpdateHandler(id, expectedVersion, input, cancellationToken);
    }

    public async Task<CustomerOperationOutcome> DeleteAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        DeleteCalls.Add((id, expectedVersion));
        return await DeleteHandler(id, expectedVersion, cancellationToken);
    }
}
