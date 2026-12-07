using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Configuration;

public sealed class FirebirdConnectionOptionsMapperTests
{
    [Fact]
    public void ToFirebirdConnectionOptions_WhenSettingsValid_MapsAllFields()
    {
        var settings = new DatabaseConnectionSettings
        {
            Version = 1,
            Server = " server01 ",
            Port = 3050,
            DatabaseAlias = " alias01 ",
            User = " app_user ",
            Password = "pass"
        };

        var options = FirebirdConnectionOptionsMapper.ToFirebirdConnectionOptions(settings);

        Assert.Equal("server01", options.Host);
        Assert.Equal(3050, options.Port);
        Assert.Equal("alias01", options.DatabaseAlias);
        Assert.Equal("app_user", options.User);
        Assert.Equal("pass", options.Password);
        Assert.Equal("UTF8", options.Charset);
    }
}
