using WpfFactory.Sample.Domain.Customers;

namespace WpfFactory.Sample.Customers.Application;

public interface ICustomerRepository
{
    // Returned entities must be detached; changing one must not persist it.
    Task<IReadOnlyList<Customer>> SearchAsync(
        CustomerSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // The tax ID is already normalized. The excluded ID is used when editing.
    Task<bool> TaxIdExistsAsync(
        string normalizedTaxId,
        Guid? excludedCustomerId = null,
        CancellationToken cancellationToken = default);

    // Writes must enforce tax ID uniqueness atomically, including after a successful precheck.
    Task<CustomerInsertResult> InsertAsync(Customer customer, CancellationToken cancellationToken = default);

    // Update compares customer.Version atomically and persists exactly customer.Version + 1 on success.
    Task<CustomerUpdateResult> UpdateAsync(Customer customer, CancellationToken cancellationToken = default);

    // Delete compares expectedVersion atomically before removing the customer.
    Task<CustomerDeleteResult> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken = default);
}
