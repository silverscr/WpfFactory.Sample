using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Wpf.Customers.Services;
using WpfFactory.Sample.Wpf.Customers.ViewModels;
using WpfFactory.Sample.Wpf.Tests.Fakes;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Customers;

public sealed class CustomerListViewModelTests
{
    [Fact]
    public async Task InitializeAsync_LoadsCustomers()
    {
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, _) => Task.FromResult<IReadOnlyList<CustomerDto>>(
            [
                new CustomerDto(Guid.NewGuid(), 1, "Alice", null, null, null),
                new CustomerDto(Guid.NewGuid(), 1, "Bob", null, null, null)
            ])
        };
        var viewModel = new CustomerListViewModel(fakeService);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, viewModel.Customers.Count);
        Assert.Equal("2 customer(s) loaded.", viewModel.InfoMessage);
    }

    [Fact]
    public async Task Search_UsesSearchTerm()
    {
        var fakeService = new FakeCustomerAppService();
        var viewModel = new CustomerListViewModel(fakeService) { SearchTerm = "ali" };

        await viewModel.SearchCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("ali", fakeService.SearchTerms.Single());
    }

    [Fact]
    public void Selection_UpdatesHasSelection()
    {
        var viewModel = new CustomerListViewModel(new FakeCustomerAppService());
        var customer = new CustomerDto(Guid.NewGuid(), 1, "Alice", null, null, null);

        viewModel.SelectedCustomer = customer;

        Assert.True(viewModel.HasSelection);
        Assert.True(viewModel.EditCommand.CanExecute(null));
        Assert.True(viewModel.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void CreateCommand_RaisesEditorRequest()
    {
        var viewModel = new CustomerListViewModel(new FakeCustomerAppService());
        CustomerEditorRequestedEventArgs? requested = null;
        viewModel.EditorRequested += (_, args) => requested = args;

        viewModel.CreateCommand.Execute(null);

        Assert.Equal("Create customer", requested?.Title);
        Assert.False(requested?.Editor.IsEditMode);
    }

    [Fact]
    public void EditCommand_WithoutSelection_DoesNotRaiseEditorRequest()
    {
        var viewModel = new CustomerListViewModel(new FakeCustomerAppService());
        var raised = false;
        viewModel.EditorRequested += (_, _) => raised = true;

        viewModel.EditCommand.Execute(null);

        Assert.False(raised);
    }

    [Fact]
    public void EditCommand_WithSelection_RaisesEditorRequest()
    {
        var viewModel = new CustomerListViewModel(new FakeCustomerAppService())
        {
            SelectedCustomer = new CustomerDto(Guid.NewGuid(), 2, "Alice", "A-1", null, null)
        };
        CustomerEditorRequestedEventArgs? requested = null;
        viewModel.EditorRequested += (_, args) => requested = args;

        viewModel.EditCommand.Execute(null);

        Assert.Equal("Edit customer", requested?.Title);
        Assert.True(requested?.Editor.IsEditMode);
        Assert.Equal(2, requested?.Editor.Version);
    }

    [Fact]
    public async Task Delete_Success_ReloadsAndSetsInfo()
    {
        var customer = new CustomerDto(Guid.NewGuid(), 1, "Alice", null, null, null);
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, _) => Task.FromResult<IReadOnlyList<CustomerDto>>([customer]),
            DeleteHandler = (_, _, _) => Task.FromResult(
                new CustomerOperationOutcome(CustomerOperationOutcomeStatus.Success, null, null))
        };
        var viewModel = new CustomerListViewModel(fakeService);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.SelectedCustomer = customer;

        await viewModel.DeleteCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Customer deleted.", viewModel.InfoMessage);
        Assert.Single(fakeService.DeleteCalls);
    }

    [Fact]
    public async Task Delete_ConcurrencyConflict_SetsError()
    {
        var customer = new CustomerDto(Guid.NewGuid(), 1, "Alice", null, null, null);
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, _) => Task.FromResult<IReadOnlyList<CustomerDto>>([customer]),
            DeleteHandler = (_, _, _) => Task.FromResult(
                new CustomerOperationOutcome(CustomerOperationOutcomeStatus.ConcurrencyConflict, null, null))
        };
        var viewModel = new CustomerListViewModel(fakeService);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.SelectedCustomer = customer;

        await viewModel.DeleteCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("The customer was modified by another user.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Delete_NotFound_SetsError()
    {
        var customer = new CustomerDto(Guid.NewGuid(), 1, "Alice", null, null, null);
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, _) => Task.FromResult<IReadOnlyList<CustomerDto>>([customer]),
            DeleteHandler = (_, _, _) => Task.FromResult(
                new CustomerOperationOutcome(CustomerOperationOutcomeStatus.CustomerNotFound, null, null))
        };
        var viewModel = new CustomerListViewModel(fakeService);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.SelectedCustomer = customer;

        await viewModel.DeleteCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("The customer no longer exists.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Search_TechnicalError_SetsError()
    {
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, _) => throw new InvalidOperationException("DB unavailable")
        };
        var viewModel = new CustomerListViewModel(fakeService);

        await viewModel.SearchCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Contains("Unexpected error:", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Search_Canceled_SetsInfoMessage()
    {
        var fakeService = new FakeCustomerAppService
        {
            SearchHandler = (_, token) => Task.FromCanceled<IReadOnlyList<CustomerDto>>(token)
        };
        var viewModel = new CustomerListViewModel(fakeService);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await viewModel.SearchCommand.ExecuteAsync(cts.Token);

        Assert.Equal("Operation was canceled.", viewModel.InfoMessage);
    }
}
