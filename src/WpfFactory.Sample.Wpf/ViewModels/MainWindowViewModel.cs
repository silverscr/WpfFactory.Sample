using WpfFactory.Sample.Wpf.Customers.ViewModels;
using WpfFactory.Sample.Wpf.Maintenance.ViewModels;
using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;

namespace WpfFactory.Sample.Wpf.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(CustomerListViewModel customers, BackupRestoreViewModel backupRestore)
    {
        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(backupRestore);
        Customers = customers;
        BackupRestore = backupRestore;
        OpenBackupRestoreCommand = new RelayCommand(OpenBackupRestore);
    }

    public event EventHandler? BackupRestoreRequested;

    public CustomerListViewModel Customers { get; }
    public BackupRestoreViewModel BackupRestore { get; }
    public RelayCommand OpenBackupRestoreCommand { get; }

    private void OpenBackupRestore()
    {
        BackupRestoreRequested?.Invoke(this, EventArgs.Empty);
    }
}
