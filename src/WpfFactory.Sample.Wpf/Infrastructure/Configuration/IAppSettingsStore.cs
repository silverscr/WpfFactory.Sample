namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public interface IAppSettingsStore
{
    Task<AppSettingsModel?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettingsModel settings, CancellationToken cancellationToken = default);
}
