using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Wpf.Customers.Services;
using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;

namespace WpfFactory.Sample.Wpf.Customers.ViewModels;

public sealed class CustomerEditorViewModel : ViewModelBase
{
    private readonly ICustomerAppService _customerService;
    private readonly Guid? _id;
    private readonly long _version;
    private string _name = string.Empty;
    private string? _taxId;
    private string? _email;
    private string? _phone;
    private bool _isSaving;
    private string? _errorMessage;

    public CustomerEditorViewModel(
        ICustomerAppService customerService,
        CustomerDto? existingCustomer = null)
    {
        ArgumentNullException.ThrowIfNull(customerService);
        _customerService = customerService;

        if (existingCustomer is not null)
        {
            _id = existingCustomer.Id;
            _version = existingCustomer.Version;
            _name = existingCustomer.Name;
            _taxId = existingCustomer.TaxId;
            _email = existingCustomer.Email;
            _phone = existingCustomer.Phone;
        }

        IsEditMode = existingCustomer is not null;
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsSaving);
        CancelCommand = new RelayCommand(Cancel);
    }

    public event EventHandler<CustomerEditorCompletedEventArgs>? Completed;

    public bool IsEditMode { get; }
    public long Version => _version;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string? TaxId
    {
        get => _taxId;
        set => SetProperty(ref _taxId, value);
    }

    public string? Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string? Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ErrorMessage = ValidateLocalInput();
        if (ErrorMessage is not null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var input = new CustomerInput(Name, TaxId, Email, Phone);
            CustomerOperationOutcome result = IsEditMode
                ? await _customerService.UpdateAsync(_id!.Value, _version, input, cancellationToken)
                : await _customerService.CreateAsync(input, cancellationToken);

            if (result.Status == CustomerOperationOutcomeStatus.Success)
            {
                Completed?.Invoke(
                    this,
                    new CustomerEditorCompletedEventArgs(CustomerEditorCompletionKind.Saved, result.Customer));
                return;
            }

            ErrorMessage = MapError(result);
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "Operation was canceled.";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Unexpected error: {exception.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void Cancel()
    {
        Completed?.Invoke(this, new CustomerEditorCompletedEventArgs(CustomerEditorCompletionKind.Canceled, null));
    }

    private string? ValidateLocalInput()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return "Name is required.";
        }

        return null;
    }

    private static string MapError(CustomerOperationOutcome result)
    {
        return result.Status switch
        {
            CustomerOperationOutcomeStatus.InvalidInput => result.InvalidField switch
            {
                CustomerInputField.Name => "Name is invalid.",
                CustomerInputField.Email => "Email is invalid.",
                CustomerInputField.Version => "The customer version is invalid.",
                CustomerInputField.Id => "The customer was not identified correctly.",
                _ => "Input is invalid."
            },
            CustomerOperationOutcomeStatus.DuplicateTaxId => "Tax ID already exists.",
            CustomerOperationOutcomeStatus.ConcurrencyConflict =>
                "The customer was modified by another user. Reload and try again.",
            CustomerOperationOutcomeStatus.CustomerNotFound =>
                "The customer no longer exists.",
            _ => "Unexpected operation result."
        };
    }
}

public enum CustomerEditorCompletionKind
{
    Saved,
    Canceled
}

public sealed class CustomerEditorCompletedEventArgs : EventArgs
{
    public CustomerEditorCompletedEventArgs(CustomerEditorCompletionKind kind, CustomerDto? customer)
    {
        Kind = kind;
        Customer = customer;
    }

    public CustomerEditorCompletionKind Kind { get; }
    public CustomerDto? Customer { get; }
}
