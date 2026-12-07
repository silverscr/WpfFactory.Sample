using System.Windows;
using WpfFactory.Sample.Wpf.Maintenance.Views;
using WpfFactory.Sample.Wpf.ViewModels;

namespace WpfFactory.Sample.Wpf.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;

    public MainWindow(MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        _viewModel = viewModel;
        _viewModel.BackupRestoreRequested += OnBackupRestoreRequested;
        Closed += OnClosed;
        DataContext = _viewModel;
    }

    private void OnBackupRestoreRequested(object? sender, EventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        var window = new BackupRestoreWindow
        {
            Owner = this,
            DataContext = _viewModel.BackupRestore
        };

        _ = window.ShowDialog();
    }

    private void OnClosed(object? sender, EventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.BackupRestoreRequested -= OnBackupRestoreRequested;
        _viewModel = null;
    }
}