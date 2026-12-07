namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

internal interface ILogFileManager
{
    string ActiveFilePath { get; }
    void EnsureDirectory();
    void RotateIfNeeded(long incomingBytes);
}
