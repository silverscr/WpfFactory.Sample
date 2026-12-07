using System.Windows;
using System.Windows.Threading;
using WpfFactory.Sample.Wpf.Configuration.ViewModels;
using WpfFactory.Sample.Wpf.Configuration.Views;
using WpfFactory.Sample.Customers.Application;
using WpfFactory.Sample.Infrastructure.Firebird.Backup;
using WpfFactory.Sample.Infrastructure.Firebird.Customers;
using WpfFactory.Sample.Wpf.Customers.Services;
using WpfFactory.Sample.Wpf.Customers.ViewModels;
using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using WpfFactory.Sample.Wpf.Infrastructure.Logging;
using WpfFactory.Sample.Wpf.Maintenance.ViewModels;
using WpfFactory.Sample.Wpf.ViewModels;
using WpfFactory.Sample.Wpf.Views;

namespace WpfFactory.Sample.Wpf;

public partial class App : Application
{
    private IAppLogger? _logger;

    protected override async void OnStartup(StartupEventArgs eventArgs)
    {
        base.OnStartup(eventArgs);
        _logger = CreateLogger();
        RegisterGlobalExceptionHandlers();
        _logger.Info("Application startup initiated.", "Startup");

        try
        {
            var settingsProvider = CreateConnectionSettingsProvider();
            var connectionTester = new FirebirdConnectionTester();
            var settings = await settingsProvider.LoadAsync(CancellationToken.None).ConfigureAwait(true);
            if (settings is null)
            {
                settings = await RequestConnectionSettingsAsync(settingsProvider, connectionTester, _logger).ConfigureAwait(true);
            }

            if (settings is null)
            {
                _logger.Warning("No connection settings available. Application startup canceled.", "Configuration");
                Shutdown(0);
                return;
            }

            var mainWindow = CreateMainWindow(settings);
            MainWindow = mainWindow;
            mainWindow.Show();
            await mainWindow
                .DataContext
                .As<MainWindowViewModel>()
                .Customers
                .InitializeAsync(CancellationToken.None)
                .ConfigureAwait(true);

            _logger.Info("Application startup completed.", "Startup");
        }
        catch (Exception exception)
        {
            _logger.Error("Application startup failed.", exception, "Startup");
            MessageBox.Show(
                $"Application startup failed: {exception.Message}",
                "Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs eventArgs)
    {
        _logger?.Info(
            $"Application closing with code {eventArgs.ApplicationExitCode}.",
            "Shutdown");
        base.OnExit(eventArgs);
    }

    private IAppLogger CreateLogger()
    {
        var options = new LoggingOptions();
        return new FileAppLogger(options);
    }

    private static IConnectionSettingsProvider CreateConnectionSettingsProvider()
    {
        var settingsStore = new JsonAppSettingsStore(ConfigurationPathProvider.GetSettingsFilePath());
        var credentialsStore = new DpapiCredentialsStore(ConfigurationPathProvider.GetCredentialsFilePath());
        var environmentVariables = new ProcessEnvironmentVariableReader();
        return new ConnectionSettingsProvider(settingsStore, credentialsStore, environmentVariables);
    }

    private static Task<DatabaseConnectionSettings?> RequestConnectionSettingsAsync(
        IConnectionSettingsProvider settingsProvider,
        IConnectionTester connectionTester,
        IAppLogger? logger)
    {
        var viewModel = new ConnectionSettingsViewModel(settingsProvider, connectionTester, logger);
        var window = new ConnectionSettingsWindow
        {
            DataContext = viewModel
        };

        var accepted = window.ShowDialog();
        if (accepted == true)
        {
            return Task.FromResult<DatabaseConnectionSettings?>(viewModel.SavedSettings);
        }

        return Task.FromResult<DatabaseConnectionSettings?>(null);
    }

    private MainWindow CreateMainWindow(DatabaseConnectionSettings settings)
    {
        var options = FirebirdConnectionOptionsMapper.ToFirebirdConnectionOptions(settings);
        var repository = new FirebirdCustomerRepository(options);
        var backupRestoreService = new FirebirdBackupRestoreService(options);
        var customerService = new CustomerService(repository);
        var appService = new CustomerAppService(customerService);
        var listViewModel = new CustomerListViewModel(appService);
        var backupRestoreViewModel = new BackupRestoreViewModel(backupRestoreService, _logger);
        var mainViewModel = new MainWindowViewModel(listViewModel, backupRestoreViewModel);
        return new MainWindow(mainViewModel);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs eventArgs)
    {
        var operationId = Guid.NewGuid().ToString("N");
        _logger?.Error(
            "Unhandled dispatcher exception.",
            eventArgs.Exception,
            "Unhandled",
            operationId);
    }

    private void OnDomainUnhandledException(object? sender, UnhandledExceptionEventArgs eventArgs)
    {
        var operationId = Guid.NewGuid().ToString("N");
        _logger?.Error(
            "Unhandled app-domain exception.",
            eventArgs.ExceptionObject as Exception,
            "Unhandled",
            operationId);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs eventArgs)
    {
        var operationId = Guid.NewGuid().ToString("N");
        _logger?.Error(
            "Unobserved task exception.",
            eventArgs.Exception,
            "Unhandled",
            operationId);
        eventArgs.SetObserved();
    }
}

internal static class TypeCastExtensions
{
    public static T As<T>(this object? value) where T : class
    {
        return value as T
            ?? throw new InvalidOperationException($"Expected instance of {typeof(T).Name}.");
    }
}
