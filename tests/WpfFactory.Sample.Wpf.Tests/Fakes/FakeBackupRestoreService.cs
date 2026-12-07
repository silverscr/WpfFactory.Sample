using WpfFactory.Sample.Infrastructure.Firebird.Backup;

namespace WpfFactory.Sample.Wpf.Tests.Fakes;

internal sealed class FakeBackupRestoreService : IFirebirdBackupRestoreService
{
    public Func<BackupRequest, CancellationToken, Task<BackupResult>> CreateBackupHandler { get; set; }
        = (_, _) => Task.FromResult(new BackupResult
        {
            IsSuccess = true,
            Message = "ok",
            BackupFilePath = @"C:\temp\backup.fbk",
            MetadataFilePath = @"C:\temp\backup.fbk.json",
            OperationId = "op-backup"
        });

    public Func<RestoreRequest, CancellationToken, Task<RestoreResult>> RestoreBackupHandler { get; set; }
        = (_, _) => Task.FromResult(new RestoreResult
        {
            IsSuccess = true,
            Message = "ok",
            SchemaMigrationsCount = 1,
            OperationId = "op-restore"
        });

    public int CreateBackupCallCount { get; private set; }
    public int RestoreBackupCallCount { get; private set; }

    public Task<BackupResult> CreateBackupAsync(BackupRequest request, CancellationToken cancellationToken = default)
    {
        CreateBackupCallCount++;
        return CreateBackupHandler(request, cancellationToken);
    }

    public Task<RestoreResult> RestoreBackupAsync(RestoreRequest request, CancellationToken cancellationToken = default)
    {
        RestoreBackupCallCount++;
        return RestoreBackupHandler(request, cancellationToken);
    }
}
