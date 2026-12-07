using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Configuration;

public sealed class FirebirdConnectionOptionsValidatorTests
{
    [Fact]
    public void Validate_WithValidOptions_ReturnsNoErrors()
    {
        var options = CreateValidOptions();

        var errors = FirebirdConnectionOptionsValidator.Validate(options);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateAndThrow_WithValidOptions_DoesNotThrow()
    {
        var options = CreateValidOptions();

        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);
    }

    [Fact]
    public void ValidateAndThrow_WithInvalidOptions_ThrowsValidationExceptionWithAllErrors()
    {
        var options = new FirebirdConnectionOptions
        {
            Host = " ",
            Port = 0,
            DatabaseAlias = @"C:\data\factory.fdb",
            User = "",
            Password = " ",
            Charset = ""
        };

        var exception = Assert.Throws<FirebirdConnectionValidationException>(
            () => FirebirdConnectionOptionsValidator.ValidateAndThrow(options));

        Assert.Contains("Host is required.", exception.Errors);
        Assert.Contains("Port must be between 1 and 65535.", exception.Errors);
        Assert.Contains("DatabaseAlias cannot contain path separators or drive markers.", exception.Errors);
        Assert.Contains("User is required.", exception.Errors);
        Assert.Contains("Password is required.", exception.Errors);
        Assert.Contains("Charset is required.", exception.Errors);
    }

    [Fact]
    public void Validate_WithWhitespaceInAlias_ReturnsAliasWhitespaceError()
    {
        var options = CreateValidOptions();
        options.DatabaseAlias = "WPF FACTORY";

        var errors = FirebirdConnectionOptionsValidator.Validate(options);

        Assert.Contains("DatabaseAlias cannot contain whitespace.", errors);
    }

    [Theory]
    [InlineData("ALIAS/DB")]
    [InlineData(@"ALIAS\DB")]
    [InlineData("ALIAS:DB")]
    public void Validate_WithPathLikeAlias_ReturnsAliasPathError(string alias)
    {
        var options = CreateValidOptions();
        options.DatabaseAlias = alias;

        var errors = FirebirdConnectionOptionsValidator.Validate(options);

        Assert.Contains("DatabaseAlias cannot contain path separators or drive markers.", errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Validate_WithPortOutOfRange_ReturnsPortError(int port)
    {
        var options = CreateValidOptions();
        options.Port = port;

        var errors = FirebirdConnectionOptionsValidator.Validate(options);

        Assert.Contains("Port must be between 1 and 65535.", errors);
    }

    private static FirebirdConnectionOptions CreateValidOptions() =>
        new()
        {
            Host = "db-server",
            Port = 3050,
            DatabaseAlias = "WPF_FACTORY",
            User = "APP_USER",
            Password = "secret",
            Charset = "UTF8"
        };
}
