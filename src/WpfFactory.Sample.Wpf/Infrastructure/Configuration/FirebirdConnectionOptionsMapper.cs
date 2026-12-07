using WpfFactory.Sample.Infrastructure.Firebird.Configuration;

namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public static class FirebirdConnectionOptionsMapper
{
    public static FirebirdConnectionOptions ToFirebirdConnectionOptions(DatabaseConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ConnectionSettingsValidator.ValidateAndThrow(settings);

        return new FirebirdConnectionOptions
        {
            Host = settings.Server.Trim(),
            Port = settings.Port,
            DatabaseAlias = settings.DatabaseAlias.Trim(),
            User = settings.User.Trim(),
            Password = settings.Password,
            Charset = "UTF8"
        };
    }
}
