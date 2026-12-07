namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public static class ConnectionSettingsValidator
{
    public static IReadOnlyList<string> Validate(DatabaseConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var errors = new List<string>();

        if (settings.Version < 1)
        {
            errors.Add("Version must be at least 1.");
        }

        if (string.IsNullOrWhiteSpace(settings.Server))
        {
            errors.Add("Server is required.");
        }

        if (settings.Port is < 1 or > 65535)
        {
            errors.Add("Port must be between 1 and 65535.");
        }

        if (string.IsNullOrWhiteSpace(settings.DatabaseAlias))
        {
            errors.Add("Database alias is required.");
        }

        if (string.IsNullOrWhiteSpace(settings.User))
        {
            errors.Add("User is required.");
        }

        if (string.IsNullOrWhiteSpace(settings.Password))
        {
            errors.Add("Password is required.");
        }

        return errors;
    }

    public static void ValidateAndThrow(DatabaseConnectionSettings settings)
    {
        var errors = Validate(settings);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }
    }
}
