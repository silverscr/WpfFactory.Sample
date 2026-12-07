using WpfFactory.Sample.Infrastructure.Firebird.Backup;
using WpfFactory.Sample.Wpf.Infrastructure.Logging;
using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;

namespace WpfFactory.Sample.Wpf.Maintenance.ViewModels;

public sealed class BackupRestoreViewModel : ViewModelBase
{
    private readonly IFirebirdBackupRestoreService _service;
    private readonly IAppLogger? _logger;
    private string? _backupDirectoryPath;
    private string? _backupFilePath;
    private string? _targetDatabaseAlias;
    private bool _replaceExistingDatabase = true;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _infoMessage;

    public BackupRestoreViewModel(IFirebirdBackupRestoreService service, IAppLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
        _logger = logger;

        CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync, () => !IsBusy);
        RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync, () => !IsBusy);
    }

    public AsyncRelayCommand CreateBackupCommand { get; }
    public AsyncRelayCommand RestoreBackupCommand { get; }

    public string? BackupDirectoryPath
    {
        get => _backupDirectoryPath;
        set => SetProperty(ref _backupDirectoryPath, value);
    }

    public string? BackupFilePath
    {
        get => _backupFilePath;
        set => SetProperty(ref _backupFilePath, value);
    }

    public string? TargetDatabaseAlias
    {
        get => _targetDatabaseAlias;
        set => SetProperty(ref _targetDatabaseAlias, value);
    }

    public bool ReplaceExistingDatabase
    {
        get => _replaceExistingDatabase;
        set => SetProperty(ref _replaceExistingDatabase, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                CreateBackupCommand.RaiseCanExecuteChanged();
                RestoreBackupCommand.RaiseCanExecuteChanged();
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

    private async Task CreateBackupAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        InfoMessage = null;
        IsBusy = true;

        var operationId = Guid.NewGuid().ToString("N");
        try
        {
            var result = await _service.CreateBackupAsync(
                    new BackupRequest
                    {
                        DestinationDirectoryPath = BackupDirectoryPath,
                        OperationId = operationId
                    },
                    cancellationToken)
                .ConfigureAwait(true);

            if (result.IsSuccess)
            {
                BackupFilePath = result.BackupFilePath;
                InfoMessage = $"Backup created: {result.BackupFilePath}";
                _logger?.Info("Backup created successfully.", "Backup", operationId);
                return;
            }

            ErrorMessage = result.Message;
            _logger?.Warning($"Backup failed: {result.Message}", "Backup", operationId);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Backup failed: {exception.Message}";
            _logger?.Error("Backup execution failed.", exception, "Backup", operationId);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RestoreBackupAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        InfoMessage = null;

        if (string.IsNullOrWhiteSpace(BackupFilePath))
        {
            ErrorMessage = "Backup file path is required.";
            return;
        }

        IsBusy = true;
        var operationId = Guid.NewGuid().ToString("N");
        try
        {
            var result = await _service.RestoreBackupAsync(
                    new RestoreRequest
                    {
                        BackupFilePath = BackupFilePath,
                        TargetDatabaseAlias = TargetDatabaseAlias,
                        ReplaceExistingDatabase = ReplaceExistingDatabase,
                        OperationId = operationId
                    },
                    cancellationToken)
                .ConfigureAwait(true);

            if (result.IsSuccess)
            {
                InfoMessage = $"Restore completed. SCHEMA_MIGRATIONS rows: {result.SchemaMigrationsCount}.";
                _logger?.Info("Restore completed successfully.", "Restore", operationId);
                return;
            }

            ErrorMessage = result.Message;
            _logger?.Warning($"Restore failed: {result.Message}", "Restore", operationId);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Restore failed: {exception.Message}";
            _logger?.Error("Restore execution failed.", exception, "Restore", operationId);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
