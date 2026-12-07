using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Domain.Customers;
using Xunit;

namespace WpfFactory.Sample.Application.Tests.Customers;

public class CustomerServiceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public async Task Search_EmptyTerm_ReturnsAllAndPassesNullCriteria(string? term)
    {
        var repository = new InMemoryCustomerRepository();
        repository.Seed(Customer.Create("Alice"), Customer.Create("Bob"));
        var service = new CustomerService(repository);

        var results = await service.SearchAsync(term, TestContext.Current.CancellationToken);

        Assert.Equal(2, results.Count);
        Assert.NotNull(repository.LastSearchCriteria);
        Assert.Null(repository.LastSearchCriteria.Term);
    }

    [Theory]
    [InlineData(" ali ")]
    [InlineData("tax-12")]
    [InlineData("ALICE")]
    [InlineData("TaX-12")]
    public async Task Search_MatchesNameOrTaxIdIgnoringCase(string term)
    {
        var repository = new InMemoryCustomerRepository();
        repository.Seed(Customer.Create("Alice", "tax-123"), Customer.Create("Bob", "other"));
        var service = new CustomerService(repository);

        var results = await service.SearchAsync(term, TestContext.Current.CancellationToken);

        Assert.Equal("Alice", Assert.Single(results).Name);
        Assert.Equal(term.Trim(), repository.LastSearchCriteria?.Term);
    }

    [Fact]
    public async Task Search_DoesNotIgnoreAccents()
    {
        var repository = new InMemoryCustomerRepository();
        repository.Seed(Customer.Create("Álvaro"));
        var service = new CustomerService(repository);

        Assert.Empty(await service.SearchAsync("alvaro", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Create_ValidInput_PersistsAndReturnsNormalizedCustomer()
    {
        var repository = new InMemoryCustomerRepository();
        var service = new CustomerService(repository);

        var result = await service.CreateAsync(new("  Alice  ", "  id-1  ", "  alice@example.com  ", "  123  "), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        var customer = Assert.IsType<CustomerDto>(result.Customer);
        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal(1, customer.Version);
        Assert.Equal("Alice", customer.Name);
        Assert.Equal("ID-1", customer.TaxId);
        Assert.Equal("alice@example.com", customer.Email);
        Assert.Equal("123", customer.Phone);
        Assert.Null(result.InvalidField);
        Assert.Equal(customer, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Create_InvalidName_ReturnsInvalidInputWithoutWriting(string? name)
    {
        var repository = new InMemoryCustomerRepository();
        var result = await new CustomerService(repository).CreateAsync(new(name, null, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, result.Status);
        Assert.Equal(CustomerInputField.Name, result.InvalidField);
        Assert.Null(result.Customer);
        Assert.Equal(0, repository.InsertCalls);
    }

    [Fact]
    public async Task Create_InvalidEmail_ReturnsInvalidInputWithoutWriting()
    {
        var repository = new InMemoryCustomerRepository();
        var result = await new CustomerService(repository).CreateAsync(new("Alice", null, "invalid", null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, result.Status);
        Assert.Equal(CustomerInputField.Email, result.InvalidField);
        Assert.Equal(0, repository.InsertCalls);
    }

    [Fact]
    public async Task Create_DuplicateTaxIdInPrecheck_DoesNotInsert()
    {
        var repository = new InMemoryCustomerRepository();
        repository.Seed(Customer.Create("Bob", "ABC"));

        var result = await new CustomerService(repository).CreateAsync(new("Alice", " abc ", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.DuplicateTaxId, result.Status);
        Assert.Null(result.Customer);
        Assert.Null(result.InvalidField);
        Assert.Equal(0, repository.InsertCalls);
    }

    [Fact]
    public async Task Create_DuplicateTaxIdDuringInsert_ReturnsDuplicate()
    {
        var repository = new InMemoryCustomerRepository { DuplicateOnInsert = true };

        var result = await new CustomerService(repository).CreateAsync(new("Alice", "ABC", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.DuplicateTaxId, result.Status);
        Assert.Equal(1, repository.InsertCalls);
        Assert.Empty(await new CustomerService(repository).SearchAsync(null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Create_OptionalTaxId_AllowsMultipleCustomers()
    {
        var service = new CustomerService(new InMemoryCustomerRepository());

        Assert.Equal(CustomerOperationStatus.Success, (await service.CreateAsync(new("Alice", null, null, null), TestContext.Current.CancellationToken)).Status);
        Assert.Equal(CustomerOperationStatus.Success, (await service.CreateAsync(new("Bob", " ", null, null), TestContext.Current.CancellationToken)).Status);
    }

    [Fact]
    public async Task Update_ValidInput_PersistsNormalizedValues()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice", "OLD");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, customer.Version, new(" Bob ", " new ", " bob@example.com ", " 123 "), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        var updated = Assert.IsType<CustomerDto>(result.Customer);
        Assert.Equal(customer.Id, updated.Id);
        Assert.Equal(customer.Version + 1, updated.Version);
        Assert.Equal("Bob", updated.Name);
        Assert.Equal("NEW", updated.TaxId);
        Assert.Equal("bob@example.com", updated.Email);
        Assert.Equal("123", updated.Phone);
        Assert.Equal(updated, Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Update_NonexistentCustomer_ReturnsNotFound()
    {
        var repository = new InMemoryCustomerRepository();

        var result = await new CustomerService(repository).UpdateAsync(Guid.NewGuid(), 1, new("Alice", null, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.CustomerNotFound, result.Status);
        Assert.Equal(0, repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_SameTaxId_DoesNotConflictWithOwnCustomer()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice", "ABC");
        repository.Seed(customer);

        var result = await new CustomerService(repository).UpdateAsync(customer.Id, customer.Version, new("Alice Smith", " abc ", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        Assert.Equal("ABC", result.Customer?.TaxId);
        Assert.Equal(1, repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_TaxIdOfAnotherCustomer_ReturnsDuplicateWithoutWriting()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice", "OLD");
        repository.Seed(customer, Customer.Create("Bob", "ABC"));
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, customer.Version, new("Changed", " abc ", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.DuplicateTaxId, result.Status);
        Assert.Equal(0, repository.UpdateCalls);
        var original = Assert.Single(await service.SearchAsync("Alice", TestContext.Current.CancellationToken));
        Assert.Equal("OLD", original.TaxId);
    }

    [Fact]
    public async Task Update_DuplicateTaxIdDuringWrite_ReturnsDuplicate()
    {
        var repository = new InMemoryCustomerRepository { DuplicateOnUpdate = true };
        var customer = Customer.Create("Alice", "OLD");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, customer.Version, new("Changed", "NEW", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.DuplicateTaxId, result.Status);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal("OLD", Assert.Single(await service.SearchAsync("Alice", TestContext.Current.CancellationToken)).TaxId);
    }

    [Fact]
    public async Task Update_DeletedDuringWrite_ReturnsNotFound()
    {
        var repository = new InMemoryCustomerRepository { MissingOnUpdate = true };
        var customer = Customer.Create("Alice");
        repository.Seed(customer);

        var result = await new CustomerService(repository).UpdateAsync(customer.Id, customer.Version, new("Bob", null, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.CustomerNotFound, result.Status);
    }

    [Theory]
    [InlineData(" ", "valid@example.com", CustomerInputField.Name)]
    [InlineData("Changed", "invalid", CustomerInputField.Email)]
    public async Task Update_InvalidInput_DoesNotModifyStoredCustomer(
        string name, string email, CustomerInputField field)
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice", "OLD", "old@example.com", "123");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.UpdateAsync(customer.Id, customer.Version, new(name, "NEW", email, "456"), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, result.Status);
        Assert.Equal(field, result.InvalidField);
        Assert.Equal(0, repository.UpdateCalls);
        var original = Assert.Single(await service.SearchAsync(null, TestContext.Current.CancellationToken));
        Assert.Equal("Alice", original.Name);
        Assert.Equal("OLD", original.TaxId);
        Assert.Equal("old@example.com", original.Email);
        Assert.Equal("123", original.Phone);
    }

    [Fact]
    public async Task Delete_ExistingCustomer_RemovesCustomer()
    {
        var repository = new InMemoryCustomerRepository();
        var customer = Customer.Create("Alice");
        repository.Seed(customer);
        var service = new CustomerService(repository);

        var result = await service.DeleteAsync(customer.Id, customer.Version, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        Assert.Null(result.Customer);
        Assert.Empty(await service.SearchAsync(null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Delete_NonexistentCustomer_ReturnsNotFound()
    {
        var result = await new CustomerService(new InMemoryCustomerRepository()).DeleteAsync(Guid.NewGuid(), 1, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.CustomerNotFound, result.Status);
    }

    [Fact]
    public async Task UpdateAndDelete_EmptyId_ReturnInvalidInput()
    {
        var service = new CustomerService(new InMemoryCustomerRepository());

        var update = await service.UpdateAsync(Guid.Empty, 1, new("Alice", null, null, null), TestContext.Current.CancellationToken);
        var delete = await service.DeleteAsync(Guid.Empty, 1, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.InvalidInput, update.Status);
        Assert.Equal(CustomerInputField.Id, update.InvalidField);
        Assert.Equal(CustomerOperationStatus.InvalidInput, delete.Status);
        Assert.Equal(CustomerInputField.Id, delete.InvalidField);
    }

    [Fact]
    public async Task Operations_AlreadyCancelled_PropagateCancellation()
    {
        var service = new CustomerService(new InMemoryCustomerRepository());
        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SearchAsync(null, source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CreateAsync(new("Alice", null, null, null), source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.UpdateAsync(Guid.NewGuid(), 1, new("Alice", null, null, null), source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.DeleteAsync(Guid.NewGuid(), 1, source.Token));
    }

    [Fact]
    public async Task RepositoryCancellation_IsPropagatedAndReceivesToken()
    {
        using var source = new CancellationTokenSource();
        var repository = new InMemoryCustomerRepository
        {
            BeforeOperation = token =>
            {
                Assert.Equal(source.Token, token);
                source.Cancel();
                token.ThrowIfCancellationRequested();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new CustomerService(repository).SearchAsync("Alice", source.Token));
    }

    [Fact]
    public async Task CancellationBetweenPrecheckAndInsert_DoesNotWrite()
    {
        using var source = new CancellationTokenSource();
        var calls = 0;
        var repository = new InMemoryCustomerRepository
        {
            BeforeOperation = token =>
            {
                if (++calls == 2)
                {
                    source.Cancel();
                    token.ThrowIfCancellationRequested();
                }
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new CustomerService(repository).CreateAsync(new("Alice", "ABC", null, null), source.Token));
        Assert.Equal(0, repository.InsertCalls);
    }

    [Fact]
    public async Task RepositoryTechnicalFailure_IsPropagated()
    {
        var failure = new InvalidOperationException("Connection unavailable");
        var repository = new InMemoryCustomerRepository { BeforeOperation = _ => throw failure };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new CustomerService(repository).CreateAsync(new("Alice", "ABC", null, null), TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
    }

    [Fact]
    public async Task InsertTechnicalFailure_IsPropagated()
    {
        var failure = new InvalidOperationException("Write failed");
        var repository = new InMemoryCustomerRepository { BeforeOperation = _ => throw failure };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new CustomerService(repository).CreateAsync(new("Alice", null, null, null), TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
    }
}
