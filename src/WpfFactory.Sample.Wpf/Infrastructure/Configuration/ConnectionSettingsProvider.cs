namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class ConnectionSettingsProvider : IConnectionSettingsProvider
{
    private const string HostVariable = "WPF_FACTORY_FB_HOST";
    private const string PortVariable = "WPF_FACTORY_FB_PORT";
    private const string AliasVariable = "WPF_FACTORY_FB_DATABASE_ALIAS";
    private const string UserVariable = "WPF_FACTORY_FB_USER";
    private const string PasswordVariable = "WPF_FACTORY_FB_PASSWORD";

    private readonly IAppSettingsStore _settingsStore;
    private readonly ICredentialsStore _credentialsStore;
    private readonly IEnvironmentVariableReader _environmentVariables;

    public ConnectionSettingsProvider(
        IAppSettingsStore settingsStore,
        ICredentialsStore credentialsStore,
        IEnvironmentVariableReader environmentVariables)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(credentialsStore);
        ArgumentNullException.ThrowIfNull(environmentVariables);

        _settingsStore = settingsStore;
        _credentialsStore = credentialsStore;
        _environmentVariables = environmentVariables;
    }

    public async Task<DatabaseConnectionSettings?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var storedSettings = await TryLoadFromFilesAsync(cancellationToken);
        if (storedSettings is not null)
        {
            return storedSettings;
        }

        return TryLoadFromEnvironment();
    }

    public async Task SaveAsync(DatabaseConnectionSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ConnectionSettingsValidator.ValidateAndThrow(settings);

        var model = new AppSettingsModel
        {
            Version = settings.Version,
            Server = settings.Server.Trim(),
            Port = settings.Port,
            DatabaseAlias = settings.DatabaseAlias.Trim(),
            User = settings.User.Trim()
        };

        await _settingsStore.SaveAsync(model, cancellationToken);
        await _credentialsStore.SavePasswordAsync(settings.Password, cancellationToken);
    }

    private async Task<DatabaseConnectionSettings?> TryLoadFromFilesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var model = await _settingsStore.LoadAsync(cancellationToken);
            if (model is null)
            {
                return null;
            }

            var password = await _credentialsStore.LoadPasswordAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            var settings = new DatabaseConnectionSettings
            {
                Version = model.Version,
                Server = model.Server,
                Port = model.Port,
                DatabaseAlias = model.DatabaseAlias,
                User = model.User,
                Password = password
            };

            return ConnectionSettingsValidator.Validate(settings).Count == 0
                ? settings
                : null;
        }
        catch
        {
            return null;
        }
    }

    private DatabaseConnectionSettings? TryLoadFromEnvironment()
    {
        var host = _environmentVariables.Get(HostVariable);
        var portRaw = _environmentVariables.Get(PortVariable);
        var alias = _environmentVariables.Get(AliasVariable);
        var user = _environmentVariables.Get(UserVariable);
        var password = _environmentVariables.Get(PasswordVariable);

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(portRaw) ||
            string.IsNullOrWhiteSpace(alias) ||
            string.IsNullOrWhiteSpace(user) ||
            string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        if (!int.TryParse(portRaw, out var port))
        {
            return null;
        }

        var settings = new DatabaseConnectionSettings
        {
            Version = 1,
            Server = host,
            Port = port,
            DatabaseAlias = alias,
            User = user,
            Password = password
        };

        return ConnectionSettingsValidator.Validate(settings).Count == 0
            ? settings
            : null;
    }
}
