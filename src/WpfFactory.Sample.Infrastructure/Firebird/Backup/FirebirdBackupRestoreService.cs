using System.Text.Json;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class FirebirdBackupRestoreService : IFirebirdBackupRestoreService
{
    private static readonly JsonSerializerOptions MetadataSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly FirebirdConnectionOptions _options;
    private readonly IToolRunner _toolRunner;
    private readonly IRestoreValidationProbe _restoreValidationProbe;
    private readonly Func<DateTimeOffset> _utcNowProvider;
    private readonly SemaphoreSlim _operationGate = new(1, 1);

    public FirebirdBackupRestoreService(FirebirdConnectionOptions options)
        : this(
            options,
            new ProcessToolRunner(),
            new FirebirdRestoreValidationProbe(options, new FirebirdDbConnectionFactory()),
            () => DateTimeOffset.UtcNow)
    {
    }

    internal FirebirdBackupRestoreService(
        FirebirdConnectionOptions options,
        IToolRunner toolRunner,
        IRestoreValidationProbe restoreValidationProbe,
        Func<DateTimeOffset> utcNowProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(toolRunner);
        ArgumentNullException.ThrowIfNull(restoreValidationProbe);
        ArgumentNullException.ThrowIfNull(utcNowProvider);

        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);
        _options = options;
        _toolRunner = toolRunner;
        _restoreValidationProbe = restoreValidationProbe;
        _utcNowProvider = utcNowProvider;
    }

    public async Task<BackupResult> CreateBackupAsync(BackupRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var operationId = ResolveOperationId(request.OperationId);

        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var backupDirectory = string.IsNullOrWhiteSpace(request.DestinationDirectoryPath)
                ? BackupPathProvider.GetDefaultBackupDirectory(_options.DatabaseAlias)
                : request.DestinationDirectoryPath.Trim();
            Directory.CreateDirectory(backupDirectory);

            var backupFileName = BackupPathProvider.BuildBackupFileName(_options.DatabaseAlias, _utcNowProvider());
            var backupFilePath = Path.Combine(backupDirectory, backupFileName);
            var metadataFilePath = $"{backupFilePath}.json";
            var gbakPath = ResolveGbakPath(request.GbakPath);

            var runResult = await _toolRunner
                .RunAsync(gbakPath, BuildBackupArguments(backupFilePath), cancellationToken)
                .ConfigureAwait(false);

            if (runResult.ExitCode != 0)
            {
                return new BackupResult
                {
                    IsSuccess = false,
                    Message = BuildToolFailureMessage(runResult),
                    BackupFilePath = backupFilePath,
                    MetadataFilePath = metadataFilePath,
                    OperationId = operationId
                };
            }

            if (!File.Exists(backupFilePath))
            {
                return new BackupResult
                {
                    IsSuccess = false,
                    Message = "Backup process completed without producing the backup file.",
                    BackupFilePath = backupFilePath,
                    MetadataFilePath = metadataFilePath,
                    OperationId = operationId
                };
            }

            var metadata = CreateMetadata(backupFileName, backupFilePath, operationId);
            await WriteMetadataAsync(metadataFilePath, metadata, cancellationToken).ConfigureAwait(false);

            return new BackupResult
            {
                IsSuccess = true,
                Message = "Backup completed successfully.",
                BackupFilePath = backupFilePath,
                MetadataFilePath = metadataFilePath,
                OperationId = operationId
            };
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task<RestoreResult> RestoreBackupAsync(RestoreRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var operationId = ResolveOperationId(request.OperationId);
        if (string.IsNullOrWhiteSpace(request.BackupFilePath))
        {
            throw new ArgumentException("BackupFilePath is required.", nameof(request));
        }

        var backupFilePath = request.BackupFilePath.Trim();
        if (!File.Exists(backupFilePath))
        {
            throw new FileNotFoundException("Backup file was not found.", backupFilePath);
        }

        var targetAlias = string.IsNullOrWhiteSpace(request.TargetDatabaseAlias)
            ? _options.DatabaseAlias
            : request.TargetDatabaseAlias.Trim();
        ValidateTargetAlias(targetAlias);

        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var gbakPath = ResolveGbakPath(request.GbakPath);
            var runResult = await _toolRunner
                .RunAsync(
                    gbakPath,
                    BuildRestoreArguments(backupFilePath, targetAlias, request.ReplaceExistingDatabase),
                    cancellationToken)
                .ConfigureAwait(false);

            if (runResult.ExitCode != 0)
            {
                return new RestoreResult
                {
                    IsSuccess = false,
                    Message = BuildToolFailureMessage(runResult),
                    OperationId = operationId
                };
            }

            var validationResult = await _restoreValidationProbe
                .ValidateAsync(targetAlias, cancellationToken)
                .ConfigureAwait(false);

            return new RestoreResult
            {
                IsSuccess = validationResult.IsSuccess,
                Message = validationResult.Message,
                OperationId = operationId,
                SchemaMigrationsCount = validationResult.SchemaMigrationsCount
            };
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private IReadOnlyList<string> BuildBackupArguments(string backupFilePath)
    {
        var source = BuildRemoteDatabaseAddress(_options.DatabaseAlias);
        return
        [
            "-b",
            source,
            backupFilePath,
            "-user",
            _options.User,
            "-pass",
            _options.Password
        ];
    }

    private IReadOnlyList<string> BuildRestoreArguments(
        string backupFilePath,
        string targetAlias,
        bool replaceExistingDatabase)
    {
        var target = BuildRemoteDatabaseAddress(targetAlias);
        var mode = replaceExistingDatabase ? "-rep" : "-c";
        return
        [
            mode,
            backupFilePath,
            target,
            "-user",
            _options.User,
            "-pass",
            _options.Password
        ];
    }

    private string BuildRemoteDatabaseAddress(string databaseAlias)
    {
        return $"{_options.Host.Trim()}/{_options.Port}:{databaseAlias}";
    }

    private static string ResolveOperationId(string? operationId)
    {
        return string.IsNullOrWhiteSpace(operationId)
            ? Guid.NewGuid().ToString("N")
            : operationId.Trim();
    }

    private static string ResolveGbakPath(string? gbakPath)
    {
        return string.IsNullOrWhiteSpace(gbakPath)
            ? "gbak"
            : gbakPath.Trim();
    }

    private static string BuildToolFailureMessage(ToolRunResult runResult)
    {
        var details = runResult.StandardError;
        if (string.IsNullOrWhiteSpace(details))
        {
            details = runResult.StandardOutput;
        }

        var trimmed = details.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return $"Backup/restore tool failed with exit code {runResult.ExitCode}.";
        }

        return $"Backup/restore tool failed with exit code {runResult.ExitCode}: {trimmed}";
    }

    private BackupMetadata CreateMetadata(string backupFileName, string backupFilePath, string operationId)
    {
        var info = new FileInfo(backupFilePath);
        return new BackupMetadata
        {
            Version = 1,
            CreatedAtUtc = _utcNowProvider(),
            OperationId = operationId,
            Server = _options.Host,
            Port = _options.Port,
            DatabaseAlias = _options.DatabaseAlias,
            User = _options.User,
            BackupFileName = backupFileName,
            BackupSizeBytes = info.Length
        };
    }

    private static async Task WriteMetadataAsync(
        string metadataFilePath,
        BackupMetadata metadata,
        CancellationToken cancellationToken)
    {
        await using var stream = File.Create(metadataFilePath);
        await JsonSerializer.SerializeAsync(
                stream,
                metadata,
                MetadataSerializerOptions,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private void ValidateTargetAlias(string targetAlias)
    {
        var probeOptions = new FirebirdConnectionOptions
        {
            Host = _options.Host,
            Port = _options.Port,
            DatabaseAlias = targetAlias,
            User = _options.User,
            Password = _options.Password,
            Charset = _options.Charset
        };

        FirebirdConnectionOptionsValidator.ValidateAndThrow(probeOptions);
    }
}
