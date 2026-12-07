using System.Windows;
using WpfFactory.Sample.Wpf.Configuration.ViewModels;

namespace WpfFactory.Sample.Wpf.Configuration.Views;

public partial class ConnectionSettingsWindow : Window
{
    private ConnectionSettingsViewModel? _viewModel;

    public ConnectionSettingsWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
        }

        _viewModel = eventArgs.NewValue as ConnectionSettingsViewModel;
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested += OnCloseRequested;
            PasswordBox.Password = _viewModel.Password;
        }
    }

    private void OnCloseRequested(object? sender, ConnectionSettingsCloseRequestedEventArgs eventArgs)
    {
        DialogResult = eventArgs.Accepted;
        Close();
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Password = PasswordBox.Password;
    }

    private void OnClosed(object? sender, EventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.CloseRequested -= OnCloseRequested;
        _viewModel = null;
    }
}
