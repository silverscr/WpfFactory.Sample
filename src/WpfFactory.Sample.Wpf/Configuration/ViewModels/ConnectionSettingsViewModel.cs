using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using WpfFactory.Sample.Wpf.Infrastructure.Logging;
using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;

namespace WpfFactory.Sample.Wpf.Configuration.ViewModels;

public sealed class ConnectionSettingsViewModel : ViewModelBase
{
    private readonly IConnectionSettingsProvider _settingsProvider;
    private readonly IConnectionTester _connectionTester;
    private readonly IAppLogger? _logger;
    private string _server = "localhost";
    private string _port = "3050";
    private string _databaseAlias = string.Empty;
    private string _user = string.Empty;
    private string _password = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _infoMessage;

    public ConnectionSettingsViewModel(
        IConnectionSettingsProvider settingsProvider,
        IConnectionTester connectionTester,
        IAppLogger? logger = null,
        DatabaseConnectionSettings? existingSettings = null)
    {
        ArgumentNullException.ThrowIfNull(settingsProvider);
        ArgumentNullException.ThrowIfNull(connectionTester);

        _settingsProvider = settingsProvider;
        _connectionTester = connectionTester;
        _logger = logger;

        if (existingSettings is not null)
        {
            _server = existingSettings.Server;
            _port = existingSettings.Port.ToString();
            _databaseAlias = existingSettings.DatabaseAlias;
            _user = existingSettings.User;
            _password = existingSettings.Password;
        }

        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync, () => !IsBusy);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(Cancel, () => !IsBusy);
    }

    public event EventHandler<ConnectionSettingsCloseRequestedEventArgs>? CloseRequested;

    public AsyncRelayCommand TestConnectionCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }

    public DatabaseConnectionSettings? SavedSettings { get; private set; }

    public string Server
    {
        get => _server;
        set => SetProperty(ref _server, value);
    }

    public string Port
    {
        get => _port;
        set => SetProperty(ref _port, value);
    }

    public string DatabaseAlias
    {
        get => _databaseAlias;
        set => SetProperty(ref _databaseAlias, value);
    }

    public string User
    {
        get => _user;
        set => SetProperty(ref _user, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                TestConnectionCommand.RaiseCanExecuteChanged();
                SaveCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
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

    private async Task TestConnectionAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        InfoMessage = null;

        if (!TryBuildSettings(out var settings, out var validationError))
        {
            ErrorMessage = validationError;
            _logger?.Warning("Connection test input validation failed.", "Configuration");
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _connectionTester.TestAsync(settings, cancellationToken);
            if (result.IsSuccess)
            {
                InfoMessage = "Connection succeeded.";
                _logger?.Info("Connection test succeeded.", "Configuration");
                return;
            }

            ErrorMessage = $"Connection failed: {result.ErrorMessage}";
            _logger?.Warning("Connection test failed.", "Configuration");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        InfoMessage = null;

        if (!TryBuildSettings(out var settings, out var validationError))
        {
            ErrorMessage = validationError;
            _logger?.Warning("Save configuration validation failed.", "Configuration");
            return;
        }

        IsBusy = true;
        try
        {
            await _settingsProvider.SaveAsync(settings, cancellationToken);
            SavedSettings = settings;
            InfoMessage = "Configuration saved.";
            _logger?.Info("Configuration saved successfully.", "Configuration");
            CloseRequested?.Invoke(this, new ConnectionSettingsCloseRequestedEventArgs(true));
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Save failed: {exception.Message}";
            _logger?.Error("Saving configuration failed.", exception, "Configuration");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Cancel()
    {
        CloseRequested?.Invoke(this, new ConnectionSettingsCloseRequestedEventArgs(false));
    }

    private bool TryBuildSettings(
        out DatabaseConnectionSettings settings,
        out string? validationError)
    {
        settings = new DatabaseConnectionSettings();
        validationError = null;

        if (!int.TryParse(Port, out var port))
        {
            validationError = "Port must be a valid integer.";
            return false;
        }

        settings = new DatabaseConnectionSettings
        {
            Version = 1,
            Server = Server,
            Port = port,
            DatabaseAlias = DatabaseAlias,
            User = User,
            Password = Password
        };

        var errors = ConnectionSettingsValidator.Validate(settings);
        if (errors.Count == 0)
        {
            return true;
        }

        validationError = string.Join(" ", errors);
        return false;
    }
}

public sealed class ConnectionSettingsCloseRequestedEventArgs : EventArgs
{
    public ConnectionSettingsCloseRequestedEventArgs(bool accepted)
    {
        Accepted = accepted;
    }

    public bool Accepted { get; }
}
