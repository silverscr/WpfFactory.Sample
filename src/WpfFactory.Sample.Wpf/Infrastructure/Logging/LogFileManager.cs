using System.IO;

namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

internal sealed class LogFileManager : ILogFileManager
{
    private readonly LoggingOptions _options;

    public LogFileManager(LoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    public string ActiveFilePath => Path.Combine(_options.DirectoryPath, _options.FileName);

    public void EnsureDirectory()
    {
        Directory.CreateDirectory(_options.DirectoryPath);
    }

    public void RotateIfNeeded(long incomingBytes)
    {
        EnsureDirectory();

        var active = ActiveFilePath;
        if (!File.Exists(active))
        {
            return;
        }

        var currentLength = new FileInfo(active).Length;
        if (currentLength + incomingBytes <= _options.MaxFileSizeBytes)
        {
            return;
        }

        for (var i = _options.MaxRetainedFiles - 1; i >= 1; i--)
        {
            var source = Path.Combine(_options.DirectoryPath, $"app.{i}.log");
            var destination = Path.Combine(_options.DirectoryPath, $"app.{i + 1}.log");

            if (!File.Exists(source))
            {
                continue;
            }

            if (i + 1 > _options.MaxRetainedFiles)
            {
                File.Delete(source);
                continue;
            }

            if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            File.Move(source, destination);
        }

        var firstBackup = Path.Combine(_options.DirectoryPath, "app.1.log");
        if (File.Exists(firstBackup))
        {
            File.Delete(firstBackup);
        }

        File.Move(active, firstBackup);
    }
}
