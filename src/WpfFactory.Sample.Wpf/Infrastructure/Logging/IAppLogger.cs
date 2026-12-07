namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

public interface IAppLogger
{
    void Debug(string message, string? context = null, string? operationId = null);
    void Info(string message, string? context = null, string? operationId = null);
    void Warning(string message, string? context = null, string? operationId = null);
    void Error(string message, Exception? exception = null, string? context = null, string? operationId = null);
}
