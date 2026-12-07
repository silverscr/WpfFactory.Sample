using System.IO;
using System.Text.Json;

namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class JsonAppSettingsStore : IAppSettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _settingsFilePath;

    public JsonAppSettingsStore(string settingsFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFilePath);
        _settingsFilePath = settingsFilePath;
    }

    public async Task<AppSettingsModel?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsFilePath))
        {
            return null;
        }

        await using var stream = File.OpenRead(_settingsFilePath);
        var settings = await JsonSerializer.DeserializeAsync<AppSettingsModel>(
            stream,
            SerializerOptions,
            cancellationToken);

        return settings;
    }

    public async Task SaveAsync(AppSettingsModel settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var directoryPath = Path.GetDirectoryName(_settingsFilePath)
            ?? throw new InvalidOperationException("Settings path does not contain a directory.");

        Directory.CreateDirectory(directoryPath);
        var tempFilePath = $"{_settingsFilePath}.tmp";

        await using (var stream = File.Create(tempFilePath))
        {
            await JsonSerializer.SerializeAsync(
                stream,
                settings,
                SerializerOptions,
                cancellationToken);
        }

        if (File.Exists(_settingsFilePath))
        {
            File.Delete(_settingsFilePath);
        }

        File.Move(tempFilePath, _settingsFilePath);
    }
}
