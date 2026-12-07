using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

public sealed class FileAppLogger : IAppLogger
{
    private static readonly Regex PasswordAssignmentRegex =
        new(@"(?i)\b(password|pwd)\s*=\s*[^;\s]+", RegexOptions.Compiled);

    private static readonly Regex ConnectionStringLikeRegex =
        new(@"(?i)\b(Data Source|DataSource|Database|User ID|UserID|Password|Pwd)\s*=", RegexOptions.Compiled);

    private readonly object _sync = new();
    private readonly ILogFileManager _fileManager;
    private readonly ILogClock _clock;

    public FileAppLogger(LoggingOptions options)
        : this(new LogFileManager(options), new SystemLogClock())
    {
    }

    internal FileAppLogger(ILogFileManager fileManager, ILogClock clock)
    {
        ArgumentNullException.ThrowIfNull(fileManager);
        ArgumentNullException.ThrowIfNull(clock);
        _fileManager = fileManager;
        _clock = clock;
    }

    public void Debug(string message, string? context = null, string? operationId = null)
    {
        Write("DEBUG", message, null, context, operationId);
    }

    public void Info(string message, string? context = null, string? operationId = null)
    {
        Write("INFO", message, null, context, operationId);
    }

    public void Warning(string message, string? context = null, string? operationId = null)
    {
        Write("WARN", message, null, context, operationId);
    }

    public void Error(string message, Exception? exception = null, string? context = null, string? operationId = null)
    {
        Write("ERROR", message, exception, context, operationId);
    }

    private void Write(string level, string message, Exception? exception, string? context, string? operationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(level);
        ArgumentNullException.ThrowIfNull(message);

        var utc = _clock.UtcNow.ToString("O");
        var cleanMessage = Sanitize(message);
        var cleanContext = string.IsNullOrWhiteSpace(context) ? "-" : Sanitize(context);
        var cleanOperationId = string.IsNullOrWhiteSpace(operationId) ? "-" : Sanitize(operationId);
        var line = new StringBuilder()
            .Append(utc).Append(" | ")
            .Append(level).Append(" | ")
            .Append("op=").Append(cleanOperationId).Append(" | ")
            .Append(cleanContext).Append(" | ")
            .Append(cleanMessage);

        if (exception is not null)
        {
            line.Append(" | exType=").Append(Sanitize(exception.GetType().FullName ?? exception.GetType().Name));
            line.Append(" | exMessage=").Append(Sanitize(exception.Message));
            if (!string.IsNullOrWhiteSpace(exception.StackTrace))
            {
                line.Append(" | exStack=").Append(Sanitize(exception.StackTrace.Replace(Environment.NewLine, " | ")));
            }
        }

        line.AppendLine();
        var encoded = Encoding.UTF8.GetBytes(line.ToString());

        lock (_sync)
        {
            _fileManager.EnsureDirectory();
            _fileManager.RotateIfNeeded(encoded.Length);
            File.AppendAllText(_fileManager.ActiveFilePath, line.ToString(), Encoding.UTF8);
        }
    }

    private static string Sanitize(string value)
    {
        var sanitized = value;
        sanitized = PasswordAssignmentRegex.Replace(sanitized, "$1=***");

        if (ConnectionStringLikeRegex.IsMatch(sanitized) && sanitized.Contains(';'))
        {
            return "[REDACTED_CONNECTION_STRING]";
        }

        return sanitized;
    }
}
