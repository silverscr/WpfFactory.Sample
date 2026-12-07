using WpfFactory.Sample.Wpf.Infrastructure.Configuration;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Configuration;

public sealed class JsonAppSettingsStoreTests
{
    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsSettings()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var filePath = Path.Combine(tempDirectory, "settings.json");
            var store = new JsonAppSettingsStore(filePath);
            var source = new AppSettingsModel
            {
                Version = 3,
                Server = "server01",
                Port = 3055,
                DatabaseAlias = "ALIAS_01",
                User = "APP_DEV"
            };

            await store.SaveAsync(source, TestContext.Current.CancellationToken);
            var loaded = await store.LoadAsync(TestContext.Current.CancellationToken);

            var settings = Assert.IsType<AppSettingsModel>(loaded);
            Assert.Equal(3, settings.Version);
            Assert.Equal("server01", settings.Server);
            Assert.Equal(3055, settings.Port);
            Assert.Equal("ALIAS_01", settings.DatabaseAlias);
            Assert.Equal("APP_DEV", settings.User);
        }
        finally
        {
            DeleteDirectory(tempDirectory);
        }
    }

    [Fact]
    public async Task LoadAsync_WhenFileDoesNotExist_ReturnsNull()
    {
        var tempDirectory = CreateTempDirectory();
        try
        {
            var filePath = Path.Combine(tempDirectory, "settings.json");
            var store = new JsonAppSettingsStore(filePath);

            var loaded = await store.LoadAsync(TestContext.Current.CancellationToken);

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
