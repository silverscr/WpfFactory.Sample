using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Connection;

public sealed class FirebirdConnectionStringFactoryTests
{
    [Fact]
    public void Create_WithValidOptions_BuildsExpectedConnectionString()
    {
        var factory = new FirebirdConnectionStringFactory();
        var options = CreateValidOptions();

        var connectionString = factory.Create(options);
        var parsed = new FbConnectionStringBuilder(connectionString);

        Assert.Equal("db-server", parsed.DataSource);
        Assert.Equal(3050, parsed.Port);
        Assert.Equal("WPF_FACTORY", parsed.Database);
        Assert.Equal("APP_USER", parsed.UserID);
        Assert.Equal("secret", parsed.Password);
        Assert.Equal("UTF8", parsed.Charset);
    }

    [Fact]
    public void Create_WithExtraWhitespace_TrimsHostAliasUserAndCharset()
    {
        var factory = new FirebirdConnectionStringFactory();
        var options = new FirebirdConnectionOptions
        {
            Host = " db-server ",
            Port = 3050,
            DatabaseAlias = " WPF_FACTORY ",
            User = " APP_USER ",
            Password = "secret",
            Charset = " UTF8 "
        };

        var connectionString = factory.Create(options);
        var parsed = new FbConnectionStringBuilder(connectionString);

        Assert.Equal("db-server", parsed.DataSource);
        Assert.Equal("WPF_FACTORY", parsed.Database);
        Assert.Equal("APP_USER", parsed.UserID);
        Assert.Equal("UTF8", parsed.Charset);
    }

    [Fact]
    public void Create_WithInvalidOptions_ThrowsValidationException()
    {
        var factory = new FirebirdConnectionStringFactory();
        var options = CreateValidOptions();
        options.DatabaseAlias = "";

        Assert.Throws<FirebirdConnectionValidationException>(() => factory.Create(options));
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
