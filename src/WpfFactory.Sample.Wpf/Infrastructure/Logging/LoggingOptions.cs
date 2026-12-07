namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

public sealed class LoggingOptions
{
    public string DirectoryPath { get; set; } = LoggingPathProvider.GetDefaultLogDirectoryPath();
    public string FileName { get; set; } = "app.log";
    public long MaxFileSizeBytes { get; set; } = 1_048_576;
    public int MaxRetainedFiles { get; set; } = 5;
}
