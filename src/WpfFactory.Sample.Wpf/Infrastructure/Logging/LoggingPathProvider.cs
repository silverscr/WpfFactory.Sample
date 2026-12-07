using System.IO;

namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

public static class LoggingPathProvider
{
    public static string GetDefaultLogDirectoryPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "WpfFactory.Sample", "logs");
    }
}
