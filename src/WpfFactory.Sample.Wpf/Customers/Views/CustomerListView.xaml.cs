using System.Windows;
using System.Windows.Controls;
using WpfFactory.Sample.Wpf.Customers.ViewModels;

namespace WpfFactory.Sample.Wpf.Customers.Views;

public partial class CustomerListView : UserControl
{
    private CustomerListViewModel? _viewModel;

    public CustomerListView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (_viewModel is not null)
        {
            _viewModel.EditorRequested -= OnEditorRequested;
        }

        _viewModel = eventArgs.NewValue as CustomerListViewModel;
        if (_viewModel is not null)
        {
            _viewModel.EditorRequested += OnEditorRequested;
        }
    }

    private void OnEditorRequested(object? sender, CustomerEditorRequestedEventArgs eventArgs)
    {
        var editorWindow = new CustomerEditorWindow
        {
            Owner = Window.GetWindow(this),
            DataContext = eventArgs.Editor,
            Title = eventArgs.Title
        };

        _ = editorWindow.ShowDialog();
    }

    private void OnUnloaded(object sender, RoutedEventArgs eventArgs)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.EditorRequested -= OnEditorRequested;
        _viewModel = null;
    }
}
