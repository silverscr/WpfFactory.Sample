using WpfFactory.Sample.Infrastructure.Firebird.Migrations;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Migrations;

public sealed class EmbeddedFirebirdMigrationScriptProviderTests
{
    [Fact]
    public void GetScripts_ReturnsOrderedMigrationsWithChecksum()
    {
        var provider = new EmbeddedFirebirdMigrationScriptProvider();

        var scripts = provider.GetScripts();

        var first = Assert.Single(scripts);
        Assert.Equal("0001__create_customer.sql", first.Id);
        Assert.False(string.IsNullOrWhiteSpace(first.Sql));
        Assert.Equal(64, first.ChecksumSha256.Length);
    }
}
