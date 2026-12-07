using WpfFactory.Sample.Wpf.Infrastructure.Logging;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Logging;

public sealed class FileAppLoggerTests
{
    [Fact]
    public void Info_WritesOperationIdAndContext()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var logger = CreateLogger(tempDirectory);

            logger.Info("Application started", "Startup", "op-123");

            var content = File.ReadAllText(Path.Combine(tempDirectory, "app.log"));
            Assert.Contains("INFO", content);
            Assert.Contains("op=op-123", content);
            Assert.Contains("Startup", content);
            Assert.Contains("Application started", content);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public void Error_RedactsPasswordAndConnectionString()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var logger = CreateLogger(tempDirectory);

            logger.Error("Connection failed: Password=secret123 DataSource=localhost;Database=DB;User ID=SYSDBA;Password=masterkey;");

            var content = File.ReadAllText(Path.Combine(tempDirectory, "app.log"));
            Assert.DoesNotContain("secret123", content);
            Assert.DoesNotContain("masterkey", content);
            Assert.DoesNotContain("DataSource=localhost", content);
            Assert.Contains("[REDACTED_CONNECTION_STRING]", content);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public void Info_WhenFileExceedsMaxSize_Rotates()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var logger = CreateLogger(tempDirectory, 250, 3);

            for (var i = 0; i < 50; i++)
            {
                logger.Info(new string('A', 30), "Rotation", $"op-{i}");
            }

            Assert.True(File.Exists(Path.Combine(tempDirectory, "app.log")));
            Assert.True(File.Exists(Path.Combine(tempDirectory, "app.1.log")));
            var backupFiles = Directory.GetFiles(tempDirectory, "app.*.log");
            Assert.True(backupFiles.Length <= 3);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    private static FileAppLogger CreateLogger(string directory, long maxSize = 1_048_576, int retainedFiles = 5)
    {
        var options = new LoggingOptions
        {
            DirectoryPath = directory,
            FileName = "app.log",
            MaxFileSizeBytes = maxSize,
            MaxRetainedFiles = retainedFiles
        };
        return new FileAppLogger(options);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"WpfFactory.Sample.Wpf.Tests-Log-{Guid.NewGuid():N}");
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
}
