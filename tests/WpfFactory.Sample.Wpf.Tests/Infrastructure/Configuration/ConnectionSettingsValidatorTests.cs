using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Configuration;

public sealed class ConnectionSettingsValidatorTests
{
    [Fact]
    public void Validate_WhenSettingsAreValid_ReturnsNoErrors()
    {
        var settings = new DatabaseConnectionSettings
        {
            Version = 1,
            Server = "localhost",
            Port = 3050,
            DatabaseAlias = "WPF_FACTORY_DEV",
            User = "APP_DEV",
            Password = "secret"
        };

        var errors = ConnectionSettingsValidator.Validate(settings);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WhenSettingsAreInvalid_ReturnsExpectedErrors()
    {
        var settings = new DatabaseConnectionSettings
        {
            Version = 0,
            Server = "",
            Port = 70000,
            DatabaseAlias = "",
            User = "",
            Password = ""
        };

        var errors = ConnectionSettingsValidator.Validate(settings);

        Assert.Equal(6, errors.Count);
    }
}
