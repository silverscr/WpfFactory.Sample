namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public interface IConnectionSettingsProvider
{
    Task<DatabaseConnectionSettings?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(DatabaseConnectionSettings settings, CancellationToken cancellationToken = default);
}
