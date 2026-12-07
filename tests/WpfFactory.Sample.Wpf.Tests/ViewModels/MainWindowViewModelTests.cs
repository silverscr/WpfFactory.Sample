using WpfFactory.Sample.Wpf.Customers.ViewModels;
using WpfFactory.Sample.Wpf.Maintenance.ViewModels;
using WpfFactory.Sample.Wpf.Tests.Fakes;
using WpfFactory.Sample.Wpf.ViewModels;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.ViewModels;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public void Constructor_AssignsCustomersViewModel()
    {
        var customers = new CustomerListViewModel(new FakeCustomerAppService());
        var backupRestore = new BackupRestoreViewModel(new FakeBackupRestoreService());

        var viewModel = new MainWindowViewModel(customers, backupRestore);

        Assert.Same(customers, viewModel.Customers);
        Assert.Same(backupRestore, viewModel.BackupRestore);
    }

    [Fact]
    public void OpenBackupRestoreCommand_RaisesRequestEvent()
    {
        var customers = new CustomerListViewModel(new FakeCustomerAppService());
        var backupRestore = new BackupRestoreViewModel(new FakeBackupRestoreService());
        var viewModel = new MainWindowViewModel(customers, backupRestore);
        var raised = false;
        viewModel.BackupRestoreRequested += (_, _) => raised = true;

        viewModel.OpenBackupRestoreCommand.Execute(null);

        Assert.True(raised);
    }
}
