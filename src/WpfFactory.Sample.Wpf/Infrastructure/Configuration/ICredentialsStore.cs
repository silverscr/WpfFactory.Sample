namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public interface ICredentialsStore
{
    Task<string?> LoadPasswordAsync(CancellationToken cancellationToken = default);
    Task SavePasswordAsync(string password, CancellationToken cancellationToken = default);
}
