using System.Data;
using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Connection;

public sealed class FirebirdDbConnectionFactoryTests
{
    [Fact]
    public void Create_WithValidOptions_ReturnsClosedDbConnection()
    {
        var factory = new FirebirdDbConnectionFactory();
        var options = new FirebirdConnectionOptions
        {
            Host = "db-server",
            Port = 3050,
            DatabaseAlias = "WPF_FACTORY",
            User = "APP_USER",
            Password = "secret",
            Charset = "UTF8"
        };

        using var connection = factory.Create(options);
        var parsed = new FbConnectionStringBuilder(connection.ConnectionString);

        Assert.Equal(ConnectionState.Closed, connection.State);
        Assert.Equal("WPF_FACTORY", parsed.Database);
    }

    [Fact]
    public void Create_WithInvalidOptions_ThrowsValidationException()
    {
        var factory = new FirebirdDbConnectionFactory();
        var options = new FirebirdConnectionOptions
        {
            Host = "",
            Port = 3050,
            DatabaseAlias = "WPF_FACTORY",
            User = "APP_USER",
            Password = "secret",
            Charset = "UTF8"
        };

        Assert.Throws<FirebirdConnectionValidationException>(() => factory.Create(options));
    }
}
