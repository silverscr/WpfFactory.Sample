using System.Text.Json;
using WpfFactory.Sample.Infrastructure.Firebird.Backup;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Backup;

public sealed class FirebirdBackupRestoreServiceTests
{
    [Fact]
    public async Task CreateBackupAsync_WhenToolSucceeds_CreatesBackupAndMetadata()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var toolRunner = new FakeToolRunner((_, arguments) =>
            {
                var backupPath = arguments[2];
                File.WriteAllText(backupPath, "backup-content");
                return new ToolRunResult(0, "ok", string.Empty);
            });
            var service = CreateService(
                toolRunner,
                new FakeRestoreValidationProbe(),
                () => new DateTimeOffset(2025, 02, 14, 11, 12, 13, TimeSpan.Zero));

            var result = await service.CreateBackupAsync(
                new BackupRequest
                {
                    DestinationDirectoryPath = tempDirectory,
                    OperationId = "op-backup"
                },
                TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);
            Assert.Equal("op-backup", result.OperationId);
            Assert.True(File.Exists(result.BackupFilePath));
            Assert.True(File.Exists(result.MetadataFilePath));
            var backupCall = Assert.Single(toolRunner.Calls);
            Assert.Contains("-b", backupCall.Arguments);

            var metadataJson = await File.ReadAllTextAsync(result.MetadataFilePath, TestContext.Current.CancellationToken);
            var metadata = JsonSerializer.Deserialize<BackupMetadata>(
                metadataJson,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            Assert.NotNull(metadata);
            Assert.Equal("WPF_FACTORY", metadata.DatabaseAlias);
            Assert.Equal("APP_USER", metadata.User);
            Assert.DoesNotContain("password", metadataJson, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public async Task CreateBackupAsync_WhenToolFails_ReturnsFailureWithoutMetadata()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var toolRunner = new FakeToolRunner((_, _) => new ToolRunResult(1, string.Empty, "gbak failure"));
            var service = CreateService(toolRunner, new FakeRestoreValidationProbe(), () => DateTimeOffset.UtcNow);

            var result = await service.CreateBackupAsync(
                new BackupRequest
                {
                    DestinationDirectoryPath = tempDirectory
                },
                TestContext.Current.CancellationToken);

            Assert.False(result.IsSuccess);
            Assert.Contains("exit code 1", result.Message);
            Assert.False(File.Exists(result.MetadataFilePath));
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public async Task RestoreBackupAsync_WhenValidationFails_ReturnsValidationFailure()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var backupFilePath = Path.Combine(tempDirectory, "sample.fbk");
            await File.WriteAllTextAsync(backupFilePath, "content", TestContext.Current.CancellationToken);

            var toolRunner = new FakeToolRunner((_, _) => new ToolRunResult(0, string.Empty, string.Empty));
            var probe = new FakeRestoreValidationProbe
            {
                Result = new RestoreValidationResult(false, 0, "SCHEMA_MIGRATIONS table was not found after restore.")
            };
            var service = CreateService(toolRunner, probe, () => DateTimeOffset.UtcNow);

            var result = await service.RestoreBackupAsync(
                new RestoreRequest
                {
                    BackupFilePath = backupFilePath,
                    TargetDatabaseAlias = "WPF_FACTORY_RESTORED",
                    ReplaceExistingDatabase = true
                },
                TestContext.Current.CancellationToken);

            Assert.False(result.IsSuccess);
            Assert.Equal("SCHEMA_MIGRATIONS table was not found after restore.", result.Message);
            Assert.Equal(0, result.SchemaMigrationsCount);
            Assert.Equal("WPF_FACTORY_RESTORED", probe.LastAlias);
            Assert.Contains("-rep", toolRunner.Calls[0].Arguments);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public async Task RestoreBackupAsync_WhenReplaceDisabled_UsesCreateMode()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var backupFilePath = Path.Combine(tempDirectory, "sample.fbk");
            await File.WriteAllTextAsync(backupFilePath, "content", TestContext.Current.CancellationToken);

            var toolRunner = new FakeToolRunner((_, _) => new ToolRunResult(0, string.Empty, string.Empty));
            var probe = new FakeRestoreValidationProbe
            {
                Result = new RestoreValidationResult(true, 5, "ok")
            };
            var service = CreateService(toolRunner, probe, () => DateTimeOffset.UtcNow);

            var result = await service.RestoreBackupAsync(
                new RestoreRequest
                {
                    BackupFilePath = backupFilePath,
                    ReplaceExistingDatabase = false
                },
                TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);
            Assert.Equal(5, result.SchemaMigrationsCount);
            Assert.Contains("-c", toolRunner.Calls[0].Arguments);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    private static FirebirdBackupRestoreService CreateService(
        IToolRunner toolRunner,
        IRestoreValidationProbe probe,
        Func<DateTimeOffset> utcNowProvider)
    {
        return new FirebirdBackupRestoreService(
            new FirebirdConnectionOptions
            {
                Host = "localhost",
                Port = 3050,
                DatabaseAlias = "WPF_FACTORY",
                User = "APP_USER",
                Password = "secret",
                Charset = "UTF8"
            },
            toolRunner,
            probe,
            utcNowProvider);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"WpfFactory.Sample.Infrastructure.Tests-Backup-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }

    private sealed class FakeToolRunner : IToolRunner
    {
        private readonly Func<string, IReadOnlyList<string>, ToolRunResult> _handler;

        public FakeToolRunner(Func<string, IReadOnlyList<string>, ToolRunResult> handler)
        {
            _handler = handler;
        }

        public List<ToolCall> Calls { get; } = [];

        public Task<ToolRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
        {
            Calls.Add(new ToolCall(fileName, arguments.ToArray()));
            return Task.FromResult(_handler(fileName, arguments));
        }
    }

    private sealed class FakeRestoreValidationProbe : IRestoreValidationProbe
    {
        public RestoreValidationResult Result { get; set; } = new(true, 1, "Restore validated.");
        public string LastAlias { get; private set; } = string.Empty;

        public Task<RestoreValidationResult> ValidateAsync(string databaseAlias, CancellationToken cancellationToken)
        {
            LastAlias = databaseAlias;
            return Task.FromResult(Result);
        }
    }

    private sealed record ToolCall(string FileName, IReadOnlyList<string> Arguments);
}
