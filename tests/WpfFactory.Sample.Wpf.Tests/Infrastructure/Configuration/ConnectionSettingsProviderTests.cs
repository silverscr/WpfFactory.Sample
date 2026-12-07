using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Configuration;

public sealed class ConnectionSettingsProviderTests
{
    [Fact]
    public async Task LoadAsync_WhenFilesExist_ReturnsStoredSettings()
    {
        var store = new FakeAppSettingsStore
        {
            Settings = new AppSettingsModel
            {
                Version = 2,
                Server = "server-from-file",
                Port = 3050,
                DatabaseAlias = "ALIAS_FILE",
                User = "USER_FILE"
            }
        };
        var credentials = new FakeCredentialsStore { Password = "file-pass" };
        var env = new DictionaryEnvironmentVariableReader();
        var provider = new ConnectionSettingsProvider(store, credentials, env);

        var loaded = await provider.LoadAsync(TestContext.Current.CancellationToken);

        var settings = Assert.IsType<DatabaseConnectionSettings>(loaded);
        Assert.Equal(2, settings.Version);
        Assert.Equal("server-from-file", settings.Server);
        Assert.Equal(3050, settings.Port);
        Assert.Equal("ALIAS_FILE", settings.DatabaseAlias);
        Assert.Equal("USER_FILE", settings.User);
        Assert.Equal("file-pass", settings.Password);
    }

    [Fact]
    public async Task LoadAsync_WhenFilesMissing_UsesEnvironmentFallback()
    {
        var store = new FakeAppSettingsStore();
        var credentials = new FakeCredentialsStore();
        var env = new DictionaryEnvironmentVariableReader(new Dictionary<string, string?>
        {
            ["WPF_FACTORY_FB_HOST"] = "server-env",
            ["WPF_FACTORY_FB_PORT"] = "3051",
            ["WPF_FACTORY_FB_DATABASE_ALIAS"] = "ALIAS_ENV",
            ["WPF_FACTORY_FB_USER"] = "USER_ENV",
            ["WPF_FACTORY_FB_PASSWORD"] = "pass-env"
        });
        var provider = new ConnectionSettingsProvider(store, credentials, env);

        var loaded = await provider.LoadAsync(TestContext.Current.CancellationToken);

        var settings = Assert.IsType<DatabaseConnectionSettings>(loaded);
        Assert.Equal("server-env", settings.Server);
        Assert.Equal(3051, settings.Port);
        Assert.Equal("ALIAS_ENV", settings.DatabaseAlias);
        Assert.Equal("USER_ENV", settings.User);
        Assert.Equal("pass-env", settings.Password);
    }

    [Fact]
    public async Task SaveAsync_PersistsSettingsAndPasswordSeparately()
    {
        var store = new FakeAppSettingsStore();
        var credentials = new FakeCredentialsStore();
        var env = new DictionaryEnvironmentVariableReader();
        var provider = new ConnectionSettingsProvider(store, credentials, env);
        var settings = new DatabaseConnectionSettings
        {
            Version = 1,
            Server = "localhost",
            Port = 3050,
            DatabaseAlias = "WPF_FACTORY_DEV",
            User = "APP_DEV",
            Password = "pass123"
        };

        await provider.SaveAsync(settings, TestContext.Current.CancellationToken);

        var persisted = Assert.IsType<AppSettingsModel>(store.SavedSettings);
        Assert.Equal(1, persisted.Version);
        Assert.Equal("localhost", persisted.Server);
        Assert.Equal(3050, persisted.Port);
        Assert.Equal("WPF_FACTORY_DEV", persisted.DatabaseAlias);
        Assert.Equal("APP_DEV", persisted.User);
        Assert.Equal("pass123", credentials.SavedPassword);
    }

    private sealed class FakeAppSettingsStore : IAppSettingsStore
    {
        public AppSettingsModel? Settings { get; set; }
        public AppSettingsModel? SavedSettings { get; private set; }

        public Task<AppSettingsModel?> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Settings);
        }

        public Task SaveAsync(AppSettingsModel settings, CancellationToken cancellationToken = default)
        {
            SavedSettings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCredentialsStore : ICredentialsStore
    {
        public string? Password { get; set; }
        public string? SavedPassword { get; private set; }

        public Task<string?> LoadPasswordAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Password);
        }

        public Task SavePasswordAsync(string password, CancellationToken cancellationToken = default)
        {
            SavedPassword = password;
            return Task.CompletedTask;
        }
    }

    private sealed class DictionaryEnvironmentVariableReader : IEnvironmentVariableReader
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public DictionaryEnvironmentVariableReader()
            : this(new Dictionary<string, string?>())
        {
        }

        public DictionaryEnvironmentVariableReader(IReadOnlyDictionary<string, string?> values)
        {
            _values = values;
        }

        public string? Get(string name)
        {
            return _values.TryGetValue(name, out var value) ? value : null;
        }
    }
}
