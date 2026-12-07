using System.Collections.ObjectModel;
using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Wpf.Customers.Services;
using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;

namespace WpfFactory.Sample.Wpf.Customers.ViewModels;

public sealed class CustomerListViewModel : ViewModelBase
{
    private readonly ICustomerAppService _customerService;
    private CancellationTokenSource? _activeLoadSource;
    private string? _searchTerm;
    private CustomerDto? _selectedCustomer;
    private bool _isLoading;
    private string? _errorMessage;
    private string? _infoMessage;

    public CustomerListViewModel(ICustomerAppService customerService)
    {
        ArgumentNullException.ThrowIfNull(customerService);
        _customerService = customerService;
        Customers = new ObservableCollection<CustomerDto>();

        LoadCommand = new AsyncRelayCommand(LoadAsync, () => !IsLoading);
        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsLoading);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => !IsLoading && SelectedCustomer is not null);
        CreateCommand = new RelayCommand(CreateCustomer, () => !IsLoading);
        EditCommand = new RelayCommand(EditCustomer, () => !IsLoading && SelectedCustomer is not null);
    }

    public event EventHandler<CustomerEditorRequestedEventArgs>? EditorRequested;

    public ObservableCollection<CustomerDto> Customers { get; }
    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand DeleteCommand { get; }
    public RelayCommand CreateCommand { get; }
    public RelayCommand EditCommand { get; }

    public string? SearchTerm
    {
        get => _searchTerm;
        set => SetProperty(ref _searchTerm, value);
    }

    public CustomerDto? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            if (SetProperty(ref _selectedCustomer, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                EditCommand.RaiseCanExecuteChanged();
                DeleteCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasSelection => SelectedCustomer is not null;

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                LoadCommand.RaiseCanExecuteChanged();
                SearchCommand.RaiseCanExecuteChanged();
                DeleteCommand.RaiseCanExecuteChanged();
                CreateCommand.RaiseCanExecuteChanged();
                EditCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public string? InfoMessage
    {
        get => _infoMessage;
        private set => SetProperty(ref _infoMessage, value);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await ExecuteLoadAsync(null, cancellationToken);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await ExecuteLoadAsync(null, cancellationToken);
    }

    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        await ExecuteLoadAsync(SearchTerm, cancellationToken);
    }

    private async Task ExecuteLoadAsync(string? term, CancellationToken cancellationToken)
    {
        CancelActiveLoad();
        _activeLoadSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        IsLoading = true;
        ErrorMessage = null;
        InfoMessage = null;
        try
        {
            var customers = await _customerService
                .SearchAsync(term, _activeLoadSource.Token)
                .ConfigureAwait(true);

            Customers.Clear();
            foreach (var customer in customers)
            {
                Customers.Add(customer);
            }

            if (SelectedCustomer is not null)
            {
                SelectedCustomer = Customers.FirstOrDefault(customer => customer.Id == SelectedCustomer.Id);
            }

            InfoMessage = $"{Customers.Count} customer(s) loaded.";
        }
        catch (OperationCanceledException)
        {
            InfoMessage = "Operation was canceled.";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Unexpected error: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void CreateCustomer()
    {
        ErrorMessage = null;
        var editor = new CustomerEditorViewModel(_customerService);
        editor.Completed += HandleEditorCompleted;
        EditorRequested?.Invoke(this, new CustomerEditorRequestedEventArgs(editor, "Create customer"));
    }

    private void EditCustomer()
    {
        if (SelectedCustomer is null)
        {
            return;
        }

        ErrorMessage = null;
        var editor = new CustomerEditorViewModel(_customerService, SelectedCustomer);
        editor.Completed += HandleEditorCompleted;
        EditorRequested?.Invoke(this, new CustomerEditorRequestedEventArgs(editor, "Edit customer"));
    }

    private async Task DeleteAsync(CancellationToken cancellationToken)
    {
        if (SelectedCustomer is null)
        {
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        InfoMessage = null;
        try
        {
            var selected = SelectedCustomer;
            var result = await _customerService
                .DeleteAsync(selected.Id, selected.Version, cancellationToken)
                .ConfigureAwait(true);

            switch (result.Status)
            {
                case CustomerOperationOutcomeStatus.Success:
                    await ExecuteLoadAsync(SearchTerm, cancellationToken);
                    InfoMessage = "Customer deleted.";
                    break;
                case CustomerOperationOutcomeStatus.CustomerNotFound:
                    await ExecuteLoadAsync(SearchTerm, cancellationToken);
                    ErrorMessage = "The customer no longer exists.";
                    break;
                case CustomerOperationOutcomeStatus.ConcurrencyConflict:
                    await ExecuteLoadAsync(SearchTerm, cancellationToken);
                    ErrorMessage = "The customer was modified by another user.";
                    break;
                default:
                    ErrorMessage = "Delete operation failed.";
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            InfoMessage = "Operation was canceled.";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Unexpected error: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async void HandleEditorCompleted(object? sender, CustomerEditorCompletedEventArgs eventArgs)
    {
        if (sender is CustomerEditorViewModel editor)
        {
            editor.Completed -= HandleEditorCompleted;
        }

        if (eventArgs.Kind != CustomerEditorCompletionKind.Saved)
        {
            return;
        }

        await ExecuteLoadAsync(SearchTerm, CancellationToken.None);
        InfoMessage = "Customer saved.";
    }

    private void CancelActiveLoad()
    {
        if (_activeLoadSource is null)
        {
            return;
        }

        if (!_activeLoadSource.IsCancellationRequested)
        {
            _activeLoadSource.Cancel();
        }

        _activeLoadSource.Dispose();
        _activeLoadSource = null;
    }
}

public sealed class CustomerEditorRequestedEventArgs : EventArgs
{
    public CustomerEditorRequestedEventArgs(CustomerEditorViewModel editor, string title)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Editor = editor;
        Title = title;
    }

    public CustomerEditorViewModel Editor { get; }
    public string Title { get; }
}
