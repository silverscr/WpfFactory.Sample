namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public interface IConnectionTester
{
    Task<ConnectionTestResult> TestAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken = default);
}
