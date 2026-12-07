using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Domain.Customers;

namespace WpfFactory.Sample.Application.Tests.Customers;

internal sealed class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly Dictionary<Guid, Customer> _customers = new();
    private readonly object _lock = new();

    public CustomerSearchCriteria? LastSearchCriteria { get; private set; }
    public int InsertCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public bool DuplicateOnInsert { get; set; }
    public bool DuplicateOnUpdate { get; set; }
    public bool MissingOnUpdate { get; set; }
    public bool ConflictOnUpdate { get; set; }
    public bool ConflictOnDelete { get; set; }
    public Action<CancellationToken>? BeforeOperation { get; set; }

    public void Seed(params Customer[] customers)
    {
        lock (_lock)
        {
            foreach (var customer in customers)
            {
                _customers.Add(customer.Id, Copy(customer));
            }
        }
    }

    public Task<IReadOnlyList<Customer>> SearchAsync(
        CustomerSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            LastSearchCriteria = criteria;
            var matches = _customers.Values
                .Where(customer => criteria.Term is null ||
                    customer.Name.Contains(criteria.Term, StringComparison.OrdinalIgnoreCase) ||
                    (customer.TaxId?.Contains(criteria.Term, StringComparison.OrdinalIgnoreCase) ?? false))
                .Select(Copy)
                .ToArray();
            return Task.FromResult<IReadOnlyList<Customer>>(matches);
        }
    }

    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            return Task.FromResult(_customers.TryGetValue(id, out var customer) ? Copy(customer) : null);
        }
    }

    public Task<bool> TaxIdExistsAsync(
        string normalizedTaxId,
        Guid? excludedCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            return Task.FromResult(_customers.Values.Any(customer =>
                customer.Id != excludedCustomerId && customer.TaxId == normalizedTaxId));
        }
    }

    public Task<CustomerInsertResult> InsertAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            InsertCalls++;
            if (DuplicateOnInsert || _customers.Values.Any(existing =>
                    customer.TaxId is not null && existing.TaxId == customer.TaxId))
            {
                return Task.FromResult(CustomerInsertResult.DuplicateTaxId);
            }

            _customers.Add(customer.Id, Copy(customer));
            return Task.FromResult(CustomerInsertResult.Success);
        }
    }

    public Task<CustomerUpdateResult> UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            UpdateCalls++;
            if (MissingOnUpdate || !_customers.TryGetValue(customer.Id, out var existingCustomer))
            {
                return Task.FromResult(CustomerUpdateResult.CustomerNotFound);
            }

            if (ConflictOnUpdate || existingCustomer.Version != customer.Version)
            {
                return Task.FromResult(CustomerUpdateResult.ConcurrencyConflict);
            }
            if (DuplicateOnUpdate || _customers.Values.Any(existing =>
                    existing.Id != customer.Id && customer.TaxId is not null && existing.TaxId == customer.TaxId))
            {
                return Task.FromResult(CustomerUpdateResult.DuplicateTaxId);
            }

            _customers[customer.Id] = Customer.Rehydrate(customer.Id, checked(customer.Version + 1),
                customer.Name, customer.TaxId, customer.Email, customer.Phone);
            return Task.FromResult(CustomerUpdateResult.Success);
        }
    }

    public Task<CustomerDeleteResult> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken = default)
    {
        Check(cancellationToken);
        lock (_lock)
        {
            if (!_customers.TryGetValue(id, out var customer))
            {
                return Task.FromResult(CustomerDeleteResult.CustomerNotFound);
            }
            if (ConflictOnDelete || customer.Version != expectedVersion)
            {
                return Task.FromResult(CustomerDeleteResult.ConcurrencyConflict);
            }

            _customers.Remove(id);
            return Task.FromResult(CustomerDeleteResult.Success);
        }
    }

    private void Check(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        BeforeOperation?.Invoke(cancellationToken);
    }

    private static Customer Copy(Customer customer) =>
        Customer.Rehydrate(customer.Id, customer.Version, customer.Name, customer.TaxId, customer.Email, customer.Phone);
}
