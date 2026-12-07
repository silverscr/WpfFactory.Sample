using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Wpf.Customers.Services;
using WpfFactory.Sample.Wpf.Customers.ViewModels;
using WpfFactory.Sample.Wpf.Tests.Fakes;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Customers;

public sealed class CustomerEditorViewModelTests
{
    [Fact]
    public void Constructor_WithExistingCustomer_InitializesEditState()
    {
        var fakeService = new FakeCustomerAppService();
        var existing = new CustomerDto(Guid.NewGuid(), 7, "Alice", "A-1", "a@example.com", "123");

        var viewModel = new CustomerEditorViewModel(fakeService, existing);

        Assert.True(viewModel.IsEditMode);
        Assert.Equal(7, viewModel.Version);
        Assert.Equal("Alice", viewModel.Name);
        Assert.Equal("A-1", viewModel.TaxId);
        Assert.Equal("a@example.com", viewModel.Email);
        Assert.Equal("123", viewModel.Phone);
    }

    [Fact]
    public async Task Save_CreateSuccess_RaisesSaved()
    {
        var fakeService = new FakeCustomerAppService
        {
            CreateHandler = (_, _) => Task.FromResult(
                new CustomerOperationOutcome(
                    CustomerOperationOutcomeStatus.Success,
                    new CustomerDto(Guid.NewGuid(), 1, "Alice", "A-1", null, null),
                    null))
        };
        var viewModel = new CustomerEditorViewModel(fakeService)
        {
            Name = "Alice",
            TaxId = "A-1"
        };
        CustomerEditorCompletedEventArgs? completed = null;
        viewModel.Completed += (_, args) => completed = args;

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(CustomerEditorCompletionKind.Saved, completed?.Kind);
        Assert.Null(viewModel.ErrorMessage);
        Assert.Single(fakeService.CreateCalls);
    }

    [Fact]
    public async Task Save_InvalidName_DoesNotCallService()
    {
        var fakeService = new FakeCustomerAppService();
        var viewModel = new CustomerEditorViewModel(fakeService) { Name = "  " };

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Name is required.", viewModel.ErrorMessage);
        Assert.Empty(fakeService.CreateCalls);
    }

    [Fact]
    public async Task Save_DuplicateTaxId_SetsErrorMessage()
    {
        var fakeService = new FakeCustomerAppService
        {
            CreateHandler = (_, _) => Task.FromResult(
                new CustomerOperationOutcome(CustomerOperationOutcomeStatus.DuplicateTaxId, null, null))
        };
        var viewModel = new CustomerEditorViewModel(fakeService) { Name = "Alice", TaxId = "A-1" };

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Tax ID already exists.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Save_ConcurrencyConflict_SetsErrorMessage()
    {
        var existing = new CustomerDto(Guid.NewGuid(), 3, "Alice", "A-1", null, null);
        var fakeService = new FakeCustomerAppService
        {
            UpdateHandler = (_, _, _, _) => Task.FromResult(
                new CustomerOperationOutcome(CustomerOperationOutcomeStatus.ConcurrencyConflict, null, null))
        };
        var viewModel = new CustomerEditorViewModel(fakeService, existing) { Name = "Alice 2" };

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("The customer was modified by another user. Reload and try again.", viewModel.ErrorMessage);
        Assert.Single(fakeService.UpdateCalls);
        Assert.Equal(existing.Id, fakeService.UpdateCalls[0].Id);
        Assert.Equal(existing.Version, fakeService.UpdateCalls[0].Version);
    }

    [Fact]
    public void Cancel_RaisesCanceled()
    {
        var viewModel = new CustomerEditorViewModel(new FakeCustomerAppService());
        CustomerEditorCompletedEventArgs? completed = null;
        viewModel.Completed += (_, args) => completed = args;

        viewModel.CancelCommand.Execute(null);

        Assert.Equal(CustomerEditorCompletionKind.Canceled, completed?.Kind);
    }
}
