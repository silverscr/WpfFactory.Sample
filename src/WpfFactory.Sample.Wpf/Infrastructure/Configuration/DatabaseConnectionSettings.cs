namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class DatabaseConnectionSettings
{
    public int Version { get; set; } = 1;
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; } = 3050;
    public string DatabaseAlias { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
