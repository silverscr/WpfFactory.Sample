using System.Windows;
using WpfFactory.Sample.Wpf.Customers.ViewModels;

namespace WpfFactory.Sample.Wpf.Customers.Views;

public partial class CustomerEditorWindow : Window
{
    private CustomerEditorViewModel? _viewModel;

    public CustomerEditorWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnClosed;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (_viewModel is not null)
        {
            _viewModel.Completed -= OnEditorCompleted;
        }

        _viewModel = eventArgs.NewValue as CustomerEditorViewModel;
        if (_viewModel is not null)
        {
            _viewModel.Completed += OnEditorCompleted;
        }
    }

    private void OnEditorCompleted(object? sender, CustomerEditorCompletedEventArgs eventArgs)
    {
        DialogResult = eventArgs.Kind == CustomerEditorCompletionKind.Saved;
        Close();
    }

    private void OnClosed(object? sender, EventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Completed -= OnEditorCompleted;
        _viewModel = null;
    }
}
