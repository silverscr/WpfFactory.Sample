namespace WpfFactory.Sample.Infrastructure.Firebird.Configuration;

public static class FirebirdConnectionOptionsValidator
{
    public static IReadOnlyList<string> Validate(FirebirdConnectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();
        ValidateHost(options.Host, errors);
        ValidatePort(options.Port, errors);
        ValidateDatabaseAlias(options.DatabaseAlias, errors);
        ValidateUser(options.User, errors);
        ValidatePassword(options.Password, errors);
        ValidateCharset(options.Charset, errors);

        return errors;
    }

    public static void ValidateAndThrow(FirebirdConnectionOptions options)
    {
        var errors = Validate(options);
        if (errors.Count > 0)
        {
            throw new FirebirdConnectionValidationException(errors);
        }
    }

    private static void ValidateHost(string? host, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            errors.Add("Host is required.");
        }
    }

    private static void ValidatePort(int port, ICollection<string> errors)
    {
        if (port is < 1 or > 65535)
        {
            errors.Add("Port must be between 1 and 65535.");
        }
    }

    private static void ValidateDatabaseAlias(string? databaseAlias, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(databaseAlias))
        {
            errors.Add("DatabaseAlias is required.");
            return;
        }

        var trimmedAlias = databaseAlias.Trim();
        if (trimmedAlias.Any(char.IsWhiteSpace))
        {
            errors.Add("DatabaseAlias cannot contain whitespace.");
        }

        if (trimmedAlias.IndexOfAny(['\\', '/', ':']) >= 0)
        {
            errors.Add("DatabaseAlias cannot contain path separators or drive markers.");
        }
    }

    private static void ValidateUser(string? user, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(user))
        {
            errors.Add("User is required.");
        }
    }

    private static void ValidatePassword(string? password, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add("Password is required.");
        }
    }

    private static void ValidateCharset(string? charset, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(charset))
        {
            errors.Add("Charset is required.");
        }
    }
}
