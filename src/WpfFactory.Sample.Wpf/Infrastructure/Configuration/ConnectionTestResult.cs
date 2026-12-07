namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed record ConnectionTestResult(
    bool IsSuccess,
    string? ErrorMessage)
{
    public static ConnectionTestResult Success() => new(true, null);
    public static ConnectionTestResult Failed(string message) => new(false, message);
}
