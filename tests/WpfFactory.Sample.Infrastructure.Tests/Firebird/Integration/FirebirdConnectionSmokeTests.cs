using Xunit;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;

public sealed class FirebirdConnectionSmokeTests
{
    [Fact]
    public async Task OpenConnection_AuthenticatesUser_AndAccessesSmokeTable()
    {
        var settings = FirebirdIntegrationSettings.FromEnvironment();
        if (!settings.IsConfigured)
        {
            return;
        }

        var cancellationToken = TestContext.Current.CancellationToken;
        await FirebirdIntegrationDatabaseBootstrapper.EnsureReadyAsync(settings, cancellationToken);

        var options = FirebirdIntegrationTestOptionsFactory.CreateApplicationOptions(settings);
        var connectionFactory = new FirebirdDbConnectionFactory();
        await using var connection = connectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var userCommand = connection.CreateCommand();
        userCommand.CommandText = FirebirdSqlSmokeScripts.SelectCurrentUser;
        var currentUser = Convert.ToString(await userCommand.ExecuteScalarAsync(cancellationToken));
        Assert.False(string.IsNullOrWhiteSpace(currentUser));
        Assert.Equal(settings.User, currentUser, StringComparer.OrdinalIgnoreCase);

        await using var accessCommand = connection.CreateCommand();
        accessCommand.CommandText = FirebirdSqlSmokeScripts.SelectSmokeRowCount;
        var rowCount = Convert.ToInt64(await accessCommand.ExecuteScalarAsync(cancellationToken));
        Assert.True(rowCount >= 0);
    }
}
