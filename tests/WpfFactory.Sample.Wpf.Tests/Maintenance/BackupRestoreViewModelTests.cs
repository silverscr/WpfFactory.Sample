using WpfFactory.Sample.Infrastructure.Firebird.Backup;
using WpfFactory.Sample.Wpf.Maintenance.ViewModels;
using WpfFactory.Sample.Wpf.Tests.Fakes;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Maintenance;

public sealed class BackupRestoreViewModelTests
{
    [Fact]
    public async Task CreateBackupCommand_WhenSuccessful_SetsInfoAndBackupFilePath()
    {
        var service = new FakeBackupRestoreService
        {
            CreateBackupHandler = (_, _) => Task.FromResult(new BackupResult
            {
                IsSuccess = true,
                Message = "Backup completed.",
                BackupFilePath = @"C:\backups\sample.fbk",
                MetadataFilePath = @"C:\backups\sample.fbk.json",
                OperationId = "op-1"
            })
        };
        var viewModel = new BackupRestoreViewModel(service)
        {
            BackupDirectoryPath = @"C:\backups"
        };

        await viewModel.CreateBackupCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, service.CreateBackupCallCount);
        Assert.Equal(@"C:\backups\sample.fbk", viewModel.BackupFilePath);
        Assert.Contains("Backup created:", viewModel.InfoMessage);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task RestoreBackupCommand_WithoutBackupFilePath_SetsErrorAndSkipsService()
    {
        var service = new FakeBackupRestoreService();
        var viewModel = new BackupRestoreViewModel(service);

        await viewModel.RestoreBackupCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, service.RestoreBackupCallCount);
        Assert.Equal("Backup file path is required.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task RestoreBackupCommand_WhenSuccessful_SetsInfoMessageWithMigrationCount()
    {
        var service = new FakeBackupRestoreService
        {
            RestoreBackupHandler = (_, _) => Task.FromResult(new RestoreResult
            {
                IsSuccess = true,
                Message = "Restored",
                SchemaMigrationsCount = 7,
                OperationId = "op-2"
            })
        };
        var viewModel = new BackupRestoreViewModel(service)
        {
            BackupFilePath = @"C:\backups\sample.fbk"
        };

        await viewModel.RestoreBackupCommand.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, service.RestoreBackupCallCount);
        Assert.Equal("Restore completed. SCHEMA_MIGRATIONS rows: 7.", viewModel.InfoMessage);
        Assert.Null(viewModel.ErrorMessage);
    }
}
