using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Domain.Customers;
using Xunit;

namespace WpfFactory.Sample.Application.Tests.Customers;

public class CustomerConcurrencyTests
{
    [Fact]
    public async Task Search_ReturnsPersistedVersion()
    {
        var repository = new InMemoryCustomerRepository();
        repository.Seed(Customer.Rehydrate(Guid.NewGuid(), 7, "Alice"));

        var customer = Assert.Single(await new CustomerService(repository).SearchAsync(null, TestContext.Current.CancellationToken));

        Assert.Equal(7, customer.Version);
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsConflictBeforeWriting()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Rehydrate(Guid.NewGuid(), 2, "Alice", "OLD");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, 1, new("Changed", "NEW", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
        Assert.Null(result.Customer);
        Assert.Equal(0, repository.UpdateCalls);
        var stored = Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken));
        Assert.Equal("Alice", stored.Name);
        Assert.Equal("OLD", stored.TaxId);
        Assert.Equal(2, stored.Version);
    }

    [Fact]
    public async Task Update_RepositoryReportsConflict_DoesNotChangeStorage()
    {
        var repository = new InMemoryCustomerRepository { ConflictOnUpdate = true };
        var customer = Customer.Rehydrate(Guid.NewGuid(), 4, "Alice", "OLD");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, 4, new("Changed", "NEW", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
        Assert.Equal(1, repository.UpdateCalls);
        var stored = Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken));
        Assert.Equal("Alice", stored.Name);
        Assert.Equal("OLD", stored.TaxId);
        Assert.Equal(4, stored.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public async Task InvalidVersion_IsRejectedForUpdateAndDelete(long version)
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var update = await service.UpdateAsync(customer.Id, version, new("Bob", null, null, null), TestContext.Current.CancellationToken);
        var delete = await service.DeleteAsync(customer.Id, version, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, update.Status);
        Assert.Equal(CustomerInputField.Version, update.InvalidField);
        Assert.Equal(CustomerOperationStatus.InvalidInput, delete.Status);
        Assert.Equal(CustomerInputField.Version, delete.InvalidField);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal("Alice", Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Name);
    }

    [Fact]
    public async Task Update_MaxVersion_IsRejectedWithoutWriting_ButDeleteIsAllowed()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Rehydrate(Guid.NewGuid(), long.MaxValue, "Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, long.MaxValue, new("Bob", null, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, result.Status);
        Assert.Equal(CustomerInputField.Version, result.InvalidField);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(long.MaxValue, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Version);
        Assert.Equal(CustomerOperationStatus.Success, (await service.DeleteAsync(customer.Id, long.MaxValue, TestContext.Current.CancellationToken)).Status);
    }

    [Fact]
    public async Task Update_BelowMaxVersion_SucceedsWithoutOverflow()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Rehydrate(Guid.NewGuid(), long.MaxValue - 1, "Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, customer.Version, new("Bob", null, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        Assert.Equal(long.MaxValue, result.Customer?.Version);
        Assert.Equal(long.MaxValue, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Version);
    }

    [Fact]
    public async Task Delete_WithStaleVersion_ReturnsConflictWithoutDeleting()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Rehydrate(Guid.NewGuid(), 2, "Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.DeleteAsync(customer.Id, 1, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
        Assert.Equal(2, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Version);
    }

    [Fact]
    public async Task Delete_RepositoryReportsConflict_DoesNotDelete()
    {
        var repository = new InMemoryCustomerRepository { ConflictOnDelete = true };
        var customer = Customer.Create("Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.DeleteAsync(customer.Id, customer.Version, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
        Assert.Equal(customer.Id, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Id);
    }

    [Fact]
    public async Task Repository_StaleUpdateAndDelete_LeaveLatestVersionIntact()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice");
        repository.Seed(customer);
        var token = TestContext.Current.CancellationToken;
        var first = Assert.IsType<Customer>(await repository.GetByIdAsync(customer.Id, token));
        var stale = Assert.IsType<Customer>(await repository.GetByIdAsync(customer.Id, token));

        first.Update("Bob", null, null, null);
        stale.Update("Eve", null, null, null);
        Assert.Equal(CustomerUpdateResult.Success, await repository.UpdateAsync(first, token));
        Assert.Equal(1, first.Version);
        Assert.Equal(CustomerUpdateResult.ConcurrencyConflict, await repository.UpdateAsync(stale, token));
        Assert.Equal(CustomerDeleteResult.ConcurrencyConflict, await repository.DeleteAsync(customer.Id, 1, token));

        var stored = Assert.IsType<Customer>(await repository.GetByIdAsync(customer.Id, token));
        Assert.Equal("Bob", stored.Name);
        Assert.Equal(2, stored.Version);
        Assert.Equal(CustomerDeleteResult.Success, await repository.DeleteAsync(customer.Id, 2, token));
        Assert.Equal(CustomerDeleteResult.CustomerNotFound, await repository.DeleteAsync(customer.Id, 2, token));
        Assert.Equal(CustomerUpdateResult.CustomerNotFound, await repository.UpdateAsync(stale, token));
    }

    [Fact]
    public async Task UpdateAndDelete_RepositoryCancellationAndTechnicalErrorsPropagate()
    {
        var customer = Customer.Create("Alice");
        using var source = new CancellationTokenSource();
        var repository = new InMemoryCustomerRepository();
        repository.Seed(customer);
        var service = new CustomerService(repository);
        repository.BeforeOperation = token =>
        {
            Assert.Equal(source.Token, token);
            source.Cancel();
            token.ThrowIfCancellationRequested();
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.UpdateAsync(customer.Id, 1, new("Bob", null, null, null), source.Token));

        var failure = new InvalidOperationException("Connection unavailable");
        repository.BeforeOperation = _ => throw failure;
        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateAsync(customer.Id, 1, new("Bob", null, null, null), TestContext.Current.CancellationToken)));
        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeleteAsync(customer.Id, 1, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Update_CancellationAtWrite_DoesNotChangeStorage()
    {
        var customer = Customer.Create("Alice");
        using var source = new CancellationTokenSource();
        var calls = 0;
        var repository = new InMemoryCustomerRepository();
        repository.Seed(customer);
        repository.BeforeOperation = token =>
        {
            if (++calls == 2)
            {
                source.Cancel();
                token.ThrowIfCancellationRequested();
            }
        };
        var service = new CustomerService(repository);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.UpdateAsync(customer.Id, 1, new("Bob", null, null, null), source.Token));

        repository.BeforeOperation = null;
        var stored = Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken));
        Assert.Equal("Alice", stored.Name);
        Assert.Equal(1, stored.Version);
    }

    [Fact]
    public async Task Delete_CancellationAtRepository_DoesNotChangeStorage()
    {
        var customer = Customer.Create("Alice");
        using var source = new CancellationTokenSource();
        var repository = new InMemoryCustomerRepository();
        repository.Seed(customer);
        repository.BeforeOperation = token =>
        {
            source.Cancel();
            token.ThrowIfCancellationRequested();
        };
        var service = new CustomerService(repository);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.DeleteAsync(customer.Id, 1, source.Token));

        repository.BeforeOperation = null;
        Assert.Equal(customer.Id, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)).Id);
    }
}
