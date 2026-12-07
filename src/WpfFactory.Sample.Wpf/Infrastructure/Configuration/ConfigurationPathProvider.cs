using System.IO;

namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public static class ConfigurationPathProvider
{
    public static string GetConfigurationDirectoryPath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appDataPath, "WpfFactory.Sample");
    }

    public static string GetSettingsFilePath()
    {
        return Path.Combine(GetConfigurationDirectoryPath(), "settings.json");
    }

    public static string GetCredentialsFilePath()
    {
        return Path.Combine(GetConfigurationDirectoryPath(), "credentials.dat");
    }
}
