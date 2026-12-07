namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

internal sealed class FirebirdIntegrationSettings
{
    public const string HostVariable = "WPF_FACTORY_FB_HOST";
    public const string PortVariable = "WPF_FACTORY_FB_PORT";
    public const string AliasVariable = "WPF_FACTORY_FB_DATABASE_ALIAS";
    public const string UserVariable = "WPF_FACTORY_FB_USER";
    public const string PasswordVariable = "WPF_FACTORY_FB_PASSWORD";
    public const string CharsetVariable = "WPF_FACTORY_FB_CHARSET";
    public const string BootstrapUserVariable = "WPF_FACTORY_FB_BOOTSTRAP_USER";
    public const string BootstrapPasswordVariable = "WPF_FACTORY_FB_BOOTSTRAP_PASSWORD";

    private FirebirdIntegrationSettings(
        string? host,
        string? port,
        string? databaseAlias,
        string? user,
        string? password,
        string? charset,
        string? bootstrapUser,
        string? bootstrapPassword)
    {
        Host = host;
        Port = port;
        DatabaseAlias = databaseAlias;
        User = user;
        Password = password;
        Charset = string.IsNullOrWhiteSpace(charset) ? "UTF8" : charset;
        BootstrapUser = bootstrapUser;
        BootstrapPassword = bootstrapPassword;
        MissingVariables = GetMissingVariables().ToArray();
    }

    public string? Host { get; }
    public string? Port { get; }
    public string? DatabaseAlias { get; }
    public string? User { get; }
    public string? Password { get; }
    public string Charset { get; }
    public string? BootstrapUser { get; }
    public string? BootstrapPassword { get; }
    public IReadOnlyList<string> MissingVariables { get; }

    public bool IsConfigured => MissingVariables.Count == 0;

    public bool HasBootstrapCredentials =>
        !string.IsNullOrWhiteSpace(BootstrapUser) &&
        !string.IsNullOrWhiteSpace(BootstrapPassword);

    public static FirebirdIntegrationSettings FromEnvironment() =>
        new(
            Environment.GetEnvironmentVariable(HostVariable),
            Environment.GetEnvironmentVariable(PortVariable),
            Environment.GetEnvironmentVariable(AliasVariable),
            Environment.GetEnvironmentVariable(UserVariable),
            Environment.GetEnvironmentVariable(PasswordVariable),
            Environment.GetEnvironmentVariable(CharsetVariable),
            Environment.GetEnvironmentVariable(BootstrapUserVariable),
            Environment.GetEnvironmentVariable(BootstrapPasswordVariable));

    public string BuildMissingVariablesMessage() =>
        $"Firebird integration tests are not configured. Missing environment variables: {string.Join(", ", MissingVariables)}.";

    private IEnumerable<string> GetMissingVariables()
    {
        if (string.IsNullOrWhiteSpace(Host))
        {
            yield return HostVariable;
        }
        if (string.IsNullOrWhiteSpace(Port))
        {
            yield return PortVariable;
        }
        if (string.IsNullOrWhiteSpace(DatabaseAlias))
        {
            yield return AliasVariable;
        }
        if (string.IsNullOrWhiteSpace(User))
        {
            yield return UserVariable;
        }
        if (string.IsNullOrWhiteSpace(Password))
        {
            yield return PasswordVariable;
        }
    }
}
