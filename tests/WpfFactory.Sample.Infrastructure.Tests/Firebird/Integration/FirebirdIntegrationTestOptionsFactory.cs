using WpfFactory.Sample.Infrastructure.Firebird.Configuration;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

internal static class FirebirdIntegrationTestOptionsFactory
{
    public static FirebirdConnectionOptions CreateApplicationOptions(FirebirdIntegrationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        EnsureConfigured(settings);

        return new FirebirdConnectionOptions
        {
            Host = settings.Host!,
            Port = ParsePort(settings.Port!),
            DatabaseAlias = settings.DatabaseAlias!,
            User = settings.User!,
            Password = settings.Password!,
            Charset = settings.Charset
        };
    }

    public static FirebirdConnectionOptions CreateBootstrapOptions(FirebirdIntegrationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        EnsureConfigured(settings);
        if (!settings.HasBootstrapCredentials)
        {
            throw new InvalidOperationException(
                $"Bootstrap credentials are required ({FirebirdIntegrationSettings.BootstrapUserVariable}, {FirebirdIntegrationSettings.BootstrapPasswordVariable}).");
        }

        return new FirebirdConnectionOptions
        {
            Host = settings.Host!,
            Port = ParsePort(settings.Port!),
            DatabaseAlias = settings.DatabaseAlias!,
            User = settings.BootstrapUser!,
            Password = settings.BootstrapPassword!,
            Charset = settings.Charset
        };
    }

    private static void EnsureConfigured(FirebirdIntegrationSettings settings)
    {
        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException(settings.BuildMissingVariablesMessage());
        }
    }

    private static int ParsePort(string portValue)
    {
        if (!int.TryParse(portValue, out var port))
        {
            throw new InvalidOperationException(
                $"{FirebirdIntegrationSettings.PortVariable} must be a valid integer.");
        }

        return port;
    }
}
