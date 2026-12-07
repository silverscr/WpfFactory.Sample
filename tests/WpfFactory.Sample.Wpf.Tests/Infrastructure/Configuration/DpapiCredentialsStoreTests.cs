using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Configuration;

public sealed class DpapiCredentialsStoreTests
{
    [Fact]
    public async Task SavePasswordAsync_ThenLoadPasswordAsync_RoundTripsPassword()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var filePath = Path.Combine(tempDirectory, "credentials.dat");
            var store = new DpapiCredentialsStore(filePath);

            await store.SavePasswordAsync("MyPassword123", TestContext.Current.CancellationToken);
            var loaded = await store.LoadPasswordAsync(TestContext.Current.CancellationToken);

            Assert.Equal("MyPassword123", loaded);
            var raw = await File.ReadAllTextAsync(filePath, TestContext.Current.CancellationToken);
            Assert.DoesNotContain("MyPassword123", raw);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public async Task LoadPasswordAsync_WhenFileDoesNotExist_ReturnsNull()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var filePath = Path.Combine(tempDirectory, "credentials.dat");
            var store = new DpapiCredentialsStore(filePath);

            var loaded = await store.LoadPasswordAsync(TestContext.Current.CancellationToken);

            Assert.Null(loaded);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"WpfFactory.Sample.Wpf.Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }
}
