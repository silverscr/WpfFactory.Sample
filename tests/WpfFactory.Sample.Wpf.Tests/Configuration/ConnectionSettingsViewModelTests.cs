using WpfFactory.Sample.Wpf.Configuration.ViewModels;
using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Configuration;

public sealed class ConnectionSettingsViewModelTests
{
    [Fact]
    public async Task TestConnectionCommand_WhenSuccess_SetsInfoMessage()
    {
        var provider = new FakeConnectionSettingsProvider();
        var tester = new FakeConnectionTester
        {
            Result = ConnectionTestResult.Success()
        };
        var viewModel = CreateValidViewModel(provider, tester);

        await viewModel.TestConnectionCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Connection succeeded.", viewModel.InfoMessage);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task SaveCommand_WhenValid_SavesAndRequestsClose()
    {
        var provider = new FakeConnectionSettingsProvider();
        var tester = new FakeConnectionTester();
        var viewModel = CreateValidViewModel(provider, tester);
        var closed = false;
        var accepted = false;
        viewModel.CloseRequested += (_, eventArgs) =>
        {
            closed = true;
            accepted = eventArgs.Accepted;
        };

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.True(closed);
        Assert.True(accepted);
        Assert.NotNull(provider.SavedSettings);
        Assert.NotNull(viewModel.SavedSettings);
    }

    [Fact]
    public async Task SaveCommand_WhenPortIsInvalid_SetsError()
    {
        var provider = new FakeConnectionSettingsProvider();
        var tester = new FakeConnectionTester();
        var viewModel = CreateValidViewModel(provider, tester);
        viewModel.Port = "invalid";

        await viewModel.SaveCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Port must be a valid integer.", viewModel.ErrorMessage);
        Assert.Null(provider.SavedSettings);
    }

    private static ConnectionSettingsViewModel CreateValidViewModel(
        IConnectionSettingsProvider provider,
        IConnectionTester tester)
    {
        return new ConnectionSettingsViewModel(provider, tester)
        {
            Server = "localhost",
            Port = "3050",
            DatabaseAlias = "WPF_FACTORY_DEV",
            User = "APP_DEV",
            Password = "pass123"
        };
    }

    private sealed class FakeConnectionSettingsProvider : IConnectionSettingsProvider
    {
        public DatabaseConnectionSettings? SavedSettings { get; private set; }

        public Task<DatabaseConnectionSettings?> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<DatabaseConnectionSettings?>(null);
        }

        public Task SaveAsync(DatabaseConnectionSettings settings, CancellationToken cancellationToken = default)
        {
            SavedSettings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeConnectionTester : IConnectionTester
    {
        public ConnectionTestResult Result { get; set; } = ConnectionTestResult.Success();

        public Task<ConnectionTestResult> TestAsync(
            DatabaseConnectionSettings settings,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Result);
        }
    }
}
