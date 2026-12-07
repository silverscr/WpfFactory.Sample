namespace WpfFactory.Sample.Infrastructure.Firebird.Configuration;

public sealed class FirebirdConnectionValidationException : Exception
{
    public FirebirdConnectionValidationException(IReadOnlyList<string> errors)
        : base(CreateMessage(errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }

    private static string CreateMessage(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors.Count == 0
            ? "Firebird connection configuration is invalid."
            : $"Firebird connection configuration is invalid: {string.Join(" ", errors)}";
    }
}
