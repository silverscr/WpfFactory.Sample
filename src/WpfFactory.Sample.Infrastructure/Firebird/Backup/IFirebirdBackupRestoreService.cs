namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public interface IFirebirdBackupRestoreService
{
    Task<BackupResult> CreateBackupAsync(BackupRequest request, CancellationToken cancellationToken = default);
    Task<RestoreResult> RestoreBackupAsync(RestoreRequest request, CancellationToken cancellationToken = default);
}
