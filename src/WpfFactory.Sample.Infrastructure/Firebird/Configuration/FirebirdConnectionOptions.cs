namespace WpfFactory.Sample.Infrastructure.Firebird.Configuration;

public sealed class FirebirdConnectionOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 3050;
    public string DatabaseAlias { get; set; } = string.Empty;
    public string User { get; set; } = "SYSDBA";
    public string Password { get; set; } = string.Empty;
    public string Charset { get; set; } = "UTF8";
}
