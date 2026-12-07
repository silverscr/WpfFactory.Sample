namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

internal sealed class SystemLogClock : ILogClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
