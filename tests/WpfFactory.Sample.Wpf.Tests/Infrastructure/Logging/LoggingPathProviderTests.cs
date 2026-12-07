using WpfFactory.Sample.Wpf.Infrastructure.Logging;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Logging;

public sealed class LoggingPathProviderTests
{
    [Fact]
    public void GetDefaultLogDirectoryPath_ReturnsLocalAppDataPath()
    {
        var path = LoggingPathProvider.GetDefaultLogDirectoryPath();

        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.Contains("WpfFactory.Sample", path, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("logs", path, StringComparison.OrdinalIgnoreCase);
    }
}
